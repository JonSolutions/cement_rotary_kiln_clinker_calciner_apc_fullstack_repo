using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using FrameMap = System.Collections.Generic.Dictionary<string, double>;
using ResultMap = System.Collections.Generic.Dictionary<string, object>;

namespace CementRotaryKilnCli.Domain
{
    /// <summary>
    /// Module: VrmVerticalRollerMillVibrationDamper - Raw and cement Vertical Roller Mill (VRM) 
    /// </summary>
    public sealed class VrmVerticalRollerMillVibrationDamperEngine
    {
        public const double TARGET_LIME_SAT_LSF = 96.500000;
        public const double TARGET_SILICA_RATIO_SR = 2.450000;
        public const double TARGET_ALUMINA_RATIO_AR = 1.550000;
        public const double BURNING_ZONE_NOM_C = 1450.000000;
        public const double CALCINER_NOM_TEMP_C = 875.000000;
        public const double MAX_FREE_LIME_CAO_PCT = 1.800000;
        public const double MAX_SHELL_HOTSPOT_C = 365.000000;
