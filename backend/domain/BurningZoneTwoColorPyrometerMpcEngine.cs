using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using FrameMap = System.Collections.Generic.Dictionary<string, double>;
using ResultMap = System.Collections.Generic.Dictionary<string, object>;

namespace CementRotaryKilnCli.Domain
{
    /// <summary>
    /// Module: BurningZoneTwoColorPyrometerMpc - Multi-variable Model Predictive Controller
    /// </summary>
    public sealed class BurningZoneTwoColorPyrometerMpcEngine
    {
        public const double TARGET_LIME_SAT_LSF = 96.500000;
        public const double TARGET_SILICA_RATIO_SR = 2.450000;
