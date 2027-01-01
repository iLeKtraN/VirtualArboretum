# Real weather for the garden simulation

One file for each city, for `GardenYearsTests` (docs/spec/phase-3.md, C10; ADR 0044) and `ParkYearsTests` (ADR 0050). The first line is the first hour in UTC. Each later line is one hour: temperature in °C, rain in mm and drying in mm.

Temperature and rain are hourly figures for the middle of the city from NASA POWER (`T2M` and `PRECTOTCORR`, MERRA-2, https://power.larc.nasa.gov), 2016 to 2024, rounded. NASA's figures are averages over a large square. Drying is worked out from them by the formula of Hargreaves, spread over the hours of daylight.
