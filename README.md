# MaintenX – Intelligent Predictive Maintenance & Monitoring System

A starter project for monitoring industrial equipment, recording sensor readings, identifying abnormal conditions, and displaying real-time alerts.

## Technology
- ASP.NET Core 8 Web API
- ADO.NET (`Microsoft.Data.SqlClient`)
- SQL Server
- SignalR for live dashboard updates
- HTML, CSS, JavaScript, Bootstrap and Chart.js

## Requirements
- .NET 8 SDK
- SQL Server Express / Developer edition (or another SQL Server instance)
- Visual Studio 2022 or VS Code

## Setup
1. Create a SQL Server database by running `Database/schema.sql` in SQL Server Management Studio.
2. Open `src/MaintenX.Api/appsettings.json` and update `ConnectionStrings:DefaultConnection` for your SQL Server instance.
3. Open a terminal in `src/MaintenX.Api` and run:
   ```bash
   dotnet restore
   dotnet run
   ```
4. Open the URL printed in the terminal, then open `/index.html` (the app serves the dashboard from `wwwroot`).
5. Swagger is available at `/swagger` in Development.

## Demo workflow
- The database script inserts three sample machines.
- Use **Add Reading** on the dashboard to submit temperature, vibration and pressure values.
- The API evaluates the reading using transparent demo thresholds. If a threshold is exceeded, it creates an alert and broadcasts an update through SignalR.
- This is a rule-based academic prototype, not a certified industrial safety or failure-prediction system. Real predictive maintenance requires validated sensor data and a trained/validated model.

## API endpoints
- `GET /api/machines`
- `POST /api/machines`
- `GET /api/readings?machineId=1`
- `POST /api/readings`
- `GET /api/alerts?activeOnly=true`
- `PUT /api/alerts/{id}/resolve`
- `GET /api/dashboard/summary`
- SignalR hub: `/hubs/maintenance`

## Example reading request
```json
{
  "machineId": 1,
  "temperature": 92,
  "vibration": 8.2,
  "pressure": 4.1
}
```

## Notes
- Configure your own SQL Server connection string before running.
- Keep secrets out of source control. For a real deployment, use environment variables or .NET user-secrets.
- Add authentication/authorization, audit logs, input limits, and stronger prediction logic before production use.
