# Cement_Rotary_Kiln_Clinker_Calciner_Apc_Fullstack_Repo

Production service architecture and telemetry verification suite.

## Modules
- `backend/api/BallMillAcousticFolafonLevelControllerEngine.cs` (676 lines)
- `backend/api/PrecalcinerDecarbonationKineticsSimEngine.cs` (676 lines)
- `backend/api/VrmVerticalRollerMillVibrationDamperEngine.cs` (676 lines)
- `backend/api/rozin_rammler_psd_slope_strength_predictor.py` (885 lines)
- `backend/api/specific_heat_consumption_kcal_kg_auditor.py` (885 lines)
- `backend/core/BogueClinkerMineralogyPhaseSolverEngine.cs` (676 lines)
- `backend/core/GrateCoolerUndergratePressureBalancerEngine.cs` (676 lines)
- `backend/core/SncrAmmoniaSlipNoxAbatementInjectorEngine.cs` (676 lines)
- `backend/core/clinker_liter_weight_porosity_estimator.py` (885 lines)
- `backend/core/false_air_inleakage_oxygen_mass_balance.py` (885 lines)
- `backend/domain/BurningZoneTwoColorPyrometerMpcEngine.cs` (676 lines)
- `backend/domain/KilnTyreOvalizationCreepMonitorEngine.cs` (676 lines)

## Running Tests
```bash
pytest -v
python -m unittest discover -s tests
```
