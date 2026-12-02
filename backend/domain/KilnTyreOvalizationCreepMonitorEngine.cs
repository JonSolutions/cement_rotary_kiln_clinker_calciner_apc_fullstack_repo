using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using FrameMap = System.Collections.Generic.Dictionary<string, double>;
using ResultMap = System.Collections.Generic.Dictionary<string, object>;

namespace CementRotaryKilnCli.Domain
{
    /// <summary>
    /// Module: KilnTyreOvalizationCreepMonitor - Live riding-ring tyre migration clearance,
    /// </summary>
    public sealed class KilnTyreOvalizationCreepMonitorEngine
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

        public KilnTyreOvalizationCreepMonitorEngine(string nodeId, double dampingZeta = 0.72)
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
