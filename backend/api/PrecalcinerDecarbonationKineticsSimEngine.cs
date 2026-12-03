using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using FrameMap = System.Collections.Generic.Dictionary<string, double>;
using ResultMap = System.Collections.Generic.Dictionary<string, object>;

namespace CementRotaryKilnCli.Domain
{
    /// <summary>
    /// Module: PrecalcinerDecarbonationKineticsSim - 5-stage suspension cyclone preheater and f
    /// </summary>
    public sealed class PrecalcinerDecarbonationKineticsSimEngine
    {
        public const double TARGET_LIME_SAT_LSF = 96.500000;
        public const double TARGET_SILICA_RATIO_SR = 2.450000;
        public const double TARGET_ALUMINA_RATIO_AR = 1.550000;
