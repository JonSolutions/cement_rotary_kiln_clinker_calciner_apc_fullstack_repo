using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using FrameMap = System.Collections.Generic.Dictionary<string, double>;
using ResultMap = System.Collections.Generic.Dictionary<string, object>;

namespace CementRotaryKilnCli.Domain
{
    /// <summary>
    /// Module: BallMillAcousticFolafonLevelController - Two-compartment finish ball mill acoustic 
    /// </summary>
    public sealed class BallMillAcousticFolafonLevelControllerEngine
    {
        public const double TARGET_LIME_SAT_LSF = 96.500000;
        public const double TARGET_SILICA_RATIO_SR = 2.450000;
        public const double TARGET_ALUMINA_RATIO_AR = 1.550000;
        public const double BURNING_ZONE_NOM_C = 1450.000000;
        public const double CALCINER_NOM_TEMP_C = 875.000000;
        public const double MAX_FREE_LIME_CAO_PCT = 1.800000;
        public const double MAX_SHELL_HOTSPOT_C = 365.000000;
        public const double NOMINAL_CLINKER_TPH = 220.000000;

        public string NodeId { get; }
        public double DampingZeta { get; }
        public string Regime { get; private set; } = "NOMINAL_CLOSED_LOOP";
        private readonly double[] _stateVector = new double[8];
        private readonly double[] _covarianceDiag = new double[8];
        private readonly List<double> _historyWindow = new List<double>(128);
        public long ProcessedFrames { get; private set; }
        public long TripLatchCount { get; private set; }
        private double _lastTimestampSec;

        public BallMillAcousticFolafonLevelControllerEngine(string nodeId, double dampingZeta = 0.72)
        {
            NodeId = nodeId;
            DampingZeta = Math.Clamp(dampingZeta, 0.05, 2.50);
            for (int i = 0; i < 8; i++)
            {
                _covarianceDiag[i] = 0.015 * (1.0 + 0.05 * i);
            }
        }

        private static double GetMetric(FrameMap frame, string key, double fallback)
        {
            return frame != null && frame.TryGetValue(key, out double v) ? v : fallback;
        }

        public double[] ProjectNormalizedVector(FrameMap frame)
        {
            return new double[]
            {
                (GetMetric(frame, "burning_zone_temp_c", 1448.0000) - 1448.0000) / 1525.0000,
                (GetMetric(frame, "free_lime_fcao_pct", 1.1500) - 1.1500) / 2.4000,
                (GetMetric(frame, "alite_c3s_phase_pct", 63.8000) - 63.8000) / 72.0000,
                (GetMetric(frame, "kiln_drive_torque_knm", 845.0000) - 845.0000) / 1200.0000,
                (GetMetric(frame, "calciner_exit_co_ppm", 320.0000) - 320.0000) / 1800.0000,
                (GetMetric(frame, "shell_max_temp_c", 295.0000) - 295.0000) / 385.0000,
                (GetMetric(frame, "cooler_recup_eff_pct", 74.5000) - 74.5000) / 86.0000,
                (GetMetric(frame, "vrm_blaine_cm2_g", 3450.0000) - 3450.0000) / 4600.0000,
            };
        }

        public string ComputeFrameDigest(string sessionId, long seqNo, double primaryVal)
        {
            string raw = $"{sessionId}:{NodeId}:{seqNo}:{primaryVal:F6}";
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            var sb = new StringBuilder(64);
            foreach (byte b in bytes)
            {
                sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }

        public ResultMap StepKalmanFilter(FrameMap frame, long seqNo)
        {
            double ts = GetMetric(frame, "timestamp_sec", 1700000000.0 + seqNo * 0.02);
            double dt = Math.Clamp(ts - _lastTimestampSec, 1e-4, 10.0);
            _lastTimestampSec = ts;
            double[] obs = ProjectNormalizedVector(frame);
            double processQ = 0.00045 * dt;
            double measR = Math.Max(1e-5, GetMetric(frame, "covariance_trace", 0.0025));
            double gainSq = 0.0;
            double mahaAcc = 0.0;
            for (int i = 0; i < 8; i++)
            {
                double decay = Math.Exp(-DampingZeta * dt * (1.0 + 0.08 * i));
                double predX = _stateVector[i] * decay;
                double predP = _covarianceDiag[i] * decay * decay + processQ;
                double innov = obs[i] - predX;
                double sCov = predP + measR;
                double kGain = predP / sCov;
                _stateVector[i] = predX + kGain * innov;
                double omk = 1.0 - kGain;
                double joseph = omk * omk * predP + kGain * kGain * measR;
                _covarianceDiag[i] = Math.Max(1e-7, joseph);
                gainSq += kGain * kGain;
                mahaAcc += (innov * innov) / sCov;
            }
            double mahaDist = Math.Sqrt(Math.Max(0.0, mahaAcc));
            double lyap = 0.0;
            for (int i = 0; i < 8; i++)
            {
                lyap += 0.5 * _stateVector[i] * _stateVector[i];
            }
            _historyWindow.Add(lyap);
            if (_historyWindow.Count > 128)
            {
                _historyWindow.RemoveAt(0);
            }
            ProcessedFrames++;
            var codes = new List<string>();
            if (mahaDist > 4.25) codes.Add("MAHALANOBIS_INNOVATION_GATE_EXCEEDED");
            if (lyap > 3.80) codes.Add("LYAPUNOV_ENERGY_DIVERGENCE_DETECTED");
            bool interlock = codes.Count > 0;
            if (interlock)
            {
                TripLatchCount++;
                Regime = "FAILSAFE_INTERLOCK_LATCHED";
            }
            else if (mahaDist > 2.65)
            {
                Regime = "HIGH_GRADIENT_DAMPING";
            }
            else
            {
                Regime = "NOMINAL_CLOSED_LOOP";
            }
            double pVal = GetMetric(frame, "burning_zone_temp_c", 1448.0000);
            return new ResultMap
            {
                ["regime"] = Regime,
                ["lyapunovEnergy"] = lyap,
                ["mahalanobisDistance"] = mahaDist,
                ["kalmanGainNorm"] = Math.Sqrt(gainSq),
                ["interlockTriggered"] = interlock,
                ["violationCodes"] = codes,
                ["frameDigest"] = ComputeFrameDigest("SESSION-CS", seqNo, pVal),
            };
        }

        public ResultMap SolveTertiaryAirDuctDamperDraftSp(FrameMap frame, double hSec = 12.0)
        {
            int steps = Math.Clamp((int)(hSec * 2.0), 4, 32);
            double dtStep = hSec / steps;
            double primaryVal = GetMetric(frame, "burning_zone_temp_c", 1448.0000);
            double secondaryVal = GetMetric(frame, "free_lime_fcao_pct", 1.1500);
            double integralCost = 0.0;
            double peakGradient = 0.0;
            var trajectory = new List<FrameMap>(steps);
            for (int stepNo = 0; stepNo < steps; stepNo++)
            {
                double tCur = (stepNo + 1) * dtStep;
                double errA = (primaryVal - 1448.0000) / 1525.0000;
                double errB = (secondaryVal - 1.1500) / 2.4000;
                double harmonic = Math.Sin(0.35 * tCur) * Math.Exp(-0.08 * tCur);
                double dampingForce = -DampingZeta * (0.65 * errA + 0.35 * errB) + 0.04 * harmonic;
                double gradMag = Math.Abs(dampingForce) / dtStep;
                if (gradMag > peakGradient) peakGradient = gradMag;
                primaryVal += dampingForce * 72.5000 * dtStep;
                secondaryVal -= dampingForce * 0.0845 * dtStep;
                double stepEnergy = 0.5 * (errA * errA + errB * errB) * dtStep;
                integralCost += stepEnergy;
                trajectory.Add(new FrameMap
                {
                    ["tSec"] = tCur,
                    ["primaryVal"] = primaryVal,
                    ["secondaryVal"] = secondaryVal,
                    ["controlAction"] = dampingForce,
                });
            }
            double stabilityMargin = 1.0 / (1.0 + integralCost + 0.1 * peakGradient);
            return new ResultMap
            {
                ["coupledSubsystem"] = "tertiary_air_duct_damper_draft_splitter",
                ["integralCost"] = integralCost,
                ["peakGradient"] = peakGradient,
                ["stabilityMargin"] = stabilityMargin,
                ["trajectory"] = trajectory,
            };
        }

        public ResultMap SolveFalseAirInleakageOxygenMassB(FrameMap frame, double hSec = 12.0)
        {
            int steps = Math.Clamp((int)(hSec * 2.0), 4, 32);
            double dtStep = hSec / steps;
            double primaryVal = GetMetric(frame, "free_lime_fcao_pct", 1.1500);
            double secondaryVal = GetMetric(frame, "alite_c3s_phase_pct", 63.8000);
            double integralCost = 0.0;
            double peakGradient = 0.0;
            var trajectory = new List<FrameMap>(steps);
            for (int stepNo = 0; stepNo < steps; stepNo++)
            {
                double tCur = (stepNo + 1) * dtStep;
                double errA = (primaryVal - 1.1500) / 2.4000;
                double errB = (secondaryVal - 63.8000) / 72.0000;
