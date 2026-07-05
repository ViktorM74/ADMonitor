using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;

namespace ADMonitor.Infrastructure.Services;

public sealed class GoogleSheetsService
{
    private const string SpreadsheetTitle = "ADMonitor";
    private readonly IGoogleAuthService _authService;
    private readonly IPreferencesService _preferencesService;

    public GoogleSheetsService(IGoogleAuthService authService, IPreferencesService preferencesService)
    {
        _authService = authService;
        _preferencesService = preferencesService;
    }

    public async Task<SheetsService?> CreateSheetsServiceAsync(CancellationToken cancellationToken = default)
    {
        var token = await _authService.GetAccessTokenAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var credential = GoogleCredential.FromAccessToken(token);
        return new SheetsService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "ADMonitor"
        });
    }

    public async Task<string?> EnsureSpreadsheetAsync(CancellationToken cancellationToken = default)
    {
        var preferences = await _preferencesService.GetAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(preferences.SpreadsheetId))
            return preferences.SpreadsheetId;

        var token = await _authService.GetAccessTokenAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var credential = GoogleCredential.FromAccessToken(token);
        var drive = new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "ADMonitor"
        });

        var file = new Google.Apis.Drive.v3.Data.File
        {
            Name = SpreadsheetTitle,
            MimeType = "application/vnd.google-apps.spreadsheet"
        };

        var created = await drive.Files.Create(file).ExecuteAsync(cancellationToken);
        var sheets = await CreateSheetsServiceAsync(cancellationToken);
        if (sheets is null)
            return created.Id;

        await InitializeSheetsAsync(sheets, created.Id, cancellationToken);

        preferences.SpreadsheetId = created.Id;
        preferences.IsGoogleConnected = true;
        await _preferencesService.SaveAsync(preferences, cancellationToken);
        return created.Id;
    }

    public async Task PushMeasurementsAsync(
        IEnumerable<BloodPressureMeasurement> measurements,
        CancellationToken cancellationToken = default)
    {
        var spreadsheetId = await EnsureSpreadsheetAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(spreadsheetId))
            return;

        var sheets = await CreateSheetsServiceAsync(cancellationToken);
        if (sheets is null)
            return;

        var values = measurements.Select(m => (IList<object>)new List<object>
        {
            m.Id,
            m.MeasuredAt.ToString("O"),
            m.Systolic,
            m.Diastolic,
            m.Pulse,
            m.Medications,
            m.Notes
        }).ToList();

        if (values.Count == 0)
            return;

        var body = new ValueRange { Values = values };
        var request = sheets.Spreadsheets.Values.Append(body, spreadsheetId, "Measurements!A:G");
        request.ValueInputOption = SpreadsheetsResource.ValuesResource.AppendRequest.ValueInputOptionEnum.USERENTERED;
        await request.ExecuteAsync(cancellationToken);
    }

    private static async Task InitializeSheetsAsync(
        SheetsService sheets,
        string spreadsheetId,
        CancellationToken cancellationToken)
    {
        var batch = new BatchUpdateSpreadsheetRequest
        {
            Requests =
            [
                new Request
                {
                    AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Measurements" } }
                },
                new Request
                {
                    AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "Medications" } }
                },
                new Request
                {
                    AddSheet = new AddSheetRequest { Properties = new SheetProperties { Title = "MedCatalog" } }
                }
            ]
        };

        await sheets.Spreadsheets.BatchUpdate(batch, spreadsheetId).ExecuteAsync(cancellationToken);

        var headers = new ValueRange
        {
            Values =
            [
                new List<object> { "Id", "DateTime", "Systolic", "Diastolic", "Pulse", "Medications", "Notes" }
            ]
        };
        await sheets.Spreadsheets.Values
            .Update(headers, spreadsheetId, "Measurements!A1:G1")
            .ExecuteAsync(cancellationToken);
    }
}
