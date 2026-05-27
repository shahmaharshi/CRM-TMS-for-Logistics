using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoTransport.Infrastructure.ExternalApis;

// ── FMCSA DOT Lookup ──────────────────────────────────────────────────────────
public record FmcsaCarrierInfo(
    string LegalName,
    string DbaName,
    string DotNumber,
    string McNumber,
    string PhysicalAddress,
    string Phone,
    string InsuranceStatus,
    string AuthorityStatus,
    string SafetyRating,
    string? InsuranceExpiry,
    bool IsOutOfService,
    bool HasActiveMcAuthority
);

public class FmcsaService
{
    private readonly HttpClient _http;
    private readonly ILogger<FmcsaService> _logger;
    private const string BaseUrl = "https://mobile.fmcsa.dot.gov/qc/services/carriers";

    public FmcsaService(HttpClient http, ILogger<FmcsaService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<FmcsaCarrierInfo?> LookupByDotAsync(string dotNumber, string apiKey, CancellationToken ct = default)
    {
        try
        {
            var url = $"{BaseUrl}/{dotNumber}?webKey={apiKey}";
            var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("FMCSA lookup failed for DOT {Dot}: {Status}", dotNumber, response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(ct);
            var root = JsonSerializer.Deserialize<JsonElement>(json);

            var carrier = root.GetProperty("content").GetProperty("carrier");

            var legalName = GetStr(carrier, "legalName");
            var dba = GetStr(carrier, "dbaName");
            var mc = GetStr(carrier, "mcNumber");
            var phone = GetStr(carrier, "telephone");
            var addr = $"{GetStr(carrier, "phyStreet")}, {GetStr(carrier, "phyCity")}, {GetStr(carrier, "phyState")} {GetStr(carrier, "phyZipcode")}";
            var safetyRating = GetStr(carrier, "safetyRating");
            var oos = GetStr(carrier, "oosDate").Length > 0;
            var authStatus = GetStr(carrier, "operatingStatus");

            // Check active authority
            bool hasAuthority = false;
            if (carrier.TryGetProperty("items", out var items))
            {
                foreach (var item in items.EnumerateArray())
                {
                    if (GetStr(item, "type") == "COMMON" && GetStr(item, "status") == "ACTIVE")
                    { hasAuthority = true; break; }
                }
            }

            return new FmcsaCarrierInfo(
                LegalName: legalName,
                DbaName: dba,
                DotNumber: dotNumber,
                McNumber: mc.Length > 0 ? $"MC-{mc}" : "",
                PhysicalAddress: addr,
                Phone: phone,
                InsuranceStatus: "Verify at FMCSA",
                AuthorityStatus: authStatus,
                SafetyRating: safetyRating.Length > 0 ? safetyRating : "Not Rated",
                InsuranceExpiry: null,
                IsOutOfService: oos,
                HasActiveMcAuthority: hasAuthority
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "FMCSA lookup error for DOT {Dot}", dotNumber);
            return null;
        }
    }

    private static string GetStr(JsonElement el, string key) =>
        el.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? "" : "";
}

// ── Google Maps Services ──────────────────────────────────────────────────────
public record DistanceResult(double Miles, double Minutes, string Text);

public class GoogleMapsService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<GoogleMapsService> _logger;

    public GoogleMapsService(HttpClient http, IConfiguration config, ILogger<GoogleMapsService> logger)
    {
        _http = http; _config = config; _logger = logger;
    }

    public async Task<DistanceResult?> GetDistanceAsync(string origin, string destination, CancellationToken ct = default)
    {
        try
        {
            var key = _config["GoogleMaps:ApiKey"];
            var url = $"https://maps.googleapis.com/maps/api/distancematrix/json?origins={Uri.EscapeDataString(origin)}&destinations={Uri.EscapeDataString(destination)}&units=imperial&key={key}";
            var resp = await _http.GetAsync(url, ct);
            var json = await resp.Content.ReadAsStringAsync(ct);
            var root = JsonSerializer.Deserialize<JsonElement>(json);

            var element = root
                .GetProperty("rows")[0]
                .GetProperty("elements")[0];

            if (GetStr(element, "status") != "OK") return null;

            var meters = element.GetProperty("distance").GetProperty("value").GetDouble();
            var seconds = element.GetProperty("duration").GetProperty("value").GetDouble();
            var text = element.GetProperty("distance").GetProperty("text").GetString() ?? "";

            return new DistanceResult(
                Miles: meters / 1609.34,
                Minutes: seconds / 60,
                Text: text
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google Maps distance error");
            return null;
        }
    }

    private static string GetStr(JsonElement el, string key) =>
        el.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}

// ── Super Dispatch API ────────────────────────────────────────────────────────
public record SuperDispatchOrderPayload(
    string PickupCity,
    string PickupState,
    string PickupZip,
    string DeliveryCity,
    string DeliveryState,
    string DeliveryZip,
    string CustomerName,
    string CustomerPhone,
    string CustomerEmail,
    decimal Price,
    List<SdVehicle> Vehicles
);

public record SdVehicle(string Make, string Model, int Year, string Type, bool IsInop);

public record SdLoadResponse(string LoadId, string Status, string Url);

public class SuperDispatchService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<SuperDispatchService> _logger;

    public SuperDispatchService(HttpClient http, IConfiguration config, ILogger<SuperDispatchService> logger)
    {
        _http = http; _config = config; _logger = logger;
    }

    private string ApiBase => _config["SuperDispatch:ApiBase"] ?? "https://api.superdispatch.com/v1";
    private string ApiKey => _config["SuperDispatch:ApiKey"] ?? "";

    public async Task<SdLoadResponse?> PostOrderAsync(SuperDispatchOrderPayload payload, CancellationToken ct = default)
    {
        try
        {
            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Add("Authorization", $"Token {ApiKey}");

            var sdPayload = new
            {
                status = "pending",
                customer = new { name = payload.CustomerName, phone = payload.CustomerPhone, email = payload.CustomerEmail },
                price = payload.Price,
                transport_type = "Open",
                pickup = new { city = payload.PickupCity, state = payload.PickupState, zip = payload.PickupZip },
                delivery = new { city = payload.DeliveryCity, state = payload.DeliveryState, zip = payload.DeliveryZip },
                vehicles = payload.Vehicles.Select(v => new
                {
                    make = v.Make, model = v.Model, year = v.Year,
                    type = v.Type.ToLower(), is_inop = v.IsInop
                })
            };

            var resp = await _http.PostAsJsonAsync($"{ApiBase}/loads/", sdPayload, ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("Super Dispatch post failed: {Status}", resp.StatusCode);
                return null;
            }

            var json = await resp.Content.ReadAsStringAsync(ct);
            var root = JsonSerializer.Deserialize<JsonElement>(json);
            var id = root.TryGetProperty("id", out var idProp) ? idProp.GetString() ?? "" : "";
            return new SdLoadResponse(id, "posted", $"https://carrier.superdispatch.com/loads/{id}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Super Dispatch post error");
            return null;
        }
    }

    public async Task<List<JsonElement>> GetIncomingLoadsAsync(CancellationToken ct = default)
    {
        try
        {
            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Add("Authorization", $"Token {ApiKey}");
            var resp = await _http.GetAsync($"{ApiBase}/loads/?status=pending&page_size=50", ct);
            if (!resp.IsSuccessStatusCode) return new();
            var json = await resp.Content.ReadAsStringAsync(ct);
            var root = JsonSerializer.Deserialize<JsonElement>(json);
            if (root.TryGetProperty("results", out var results))
                return results.EnumerateArray().ToList();
            return new();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Super Dispatch incoming loads error");
            return new();
        }
    }
}

// ── PDF Generation using HTML template ───────────────────────────────────────
public class PdfQuoteService
{
    private readonly ILogger<PdfQuoteService> _logger;

    public PdfQuoteService(ILogger<PdfQuoteService> logger) => _logger = logger;
    private static string BuildNotesSection(string? notes) =>
    string.IsNullOrEmpty(notes)
        ? string.Empty
        : $"""
          <div class='section-title'>Notes</div>
          <p style='background:#f8fafc;padding:12px;border-radius:6px;color:#374151'>
              {notes}
          </p>
          """;
    private static string BuildVehicleRows(IEnumerable<QuoteVehicleModel> vehicles)
    {
        var rows = new StringBuilder();
        foreach (var v in vehicles)
        {
            string condition = v.IsRunning ? "Running" : "Non-running";
            rows.Append($"<tr>"
                + $"<td>{v.Year} {v.Make} {v.Model}</td>"
                + $"<td>{v.Type}</td>"
                + $"<td>{condition}</td>"
                + $"<td style='text-align:right'>${v.Price:N2}</td>"
                + "</tr>");
        }
        return rows.ToString();
    }
    public string GenerateQuoteHtml(QuoteHtmlModel model)
    {
        string vehicleRows = BuildVehicleRows(model.Vehicles);
        string carrierType = model.IsEnclosed ? "Enclosed" : "Open";
        string notesSection = BuildNotesSection(model.Notes);

        return $"""
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='utf-8'>
        <style>
            ... (styles unchanged)
        </style>
    </head>
    <body>
        <div class='header'>
            <div>
                <div class='brand'>AutoTransport CRM</div>
                <div class='brand-sub'>Professional Vehicle Transport</div>
            </div>
            <div class='quote-info'>
                <div class='quote-num'>{model.QuoteNumber}</div>
                <div>Date: {model.CreatedAt:MMM dd, yyyy}</div>
                <div>Valid until: {model.ValidUntil:MMM dd, yyyy}</div>
            </div>
        </div>

        <div class='section-title'>Customer</div>
        <div class='detail-grid'>
            <div class='detail-row'>
                <span class='detail-label'>Name</span>
                <span class='detail-value'>{model.CustomerName}</span>
            </div>
            <div class='detail-row'>
                <span class='detail-label'>Email</span>
                <span class='detail-value'>{model.CustomerEmail}</span>
            </div>
        </div>

        <div class='section-title'>Transport Route</div>
        <div class='route'>
            <div>
                <div class='route-city'>{model.PickupLocation}</div>
                <div>Pickup</div>
            </div>
            <div class='route-arrow'>&rarr;</div>
            <div>
                <div class='route-city'>{model.DeliveryLocation}</div>
                <div>Delivery</div>
            </div>
            <div style='margin-left:auto'>
                <span class='route-miles'>
                    {model.EstimatedMiles:N0} miles &middot; {carrierType} carrier
                </span>
            </div>
        </div>

        <div class='section-title'>Vehicles</div>
        <table>
            <thead>
                <tr>
                    <th>Vehicle</th>
                    <th>Type</th>
                    <th>Condition</th>
                    <th style='text-align:right'>Price</th>
                </tr>
            </thead>
            <tbody>
                {vehicleRows}
                <tr class='total-row'>
                    <td colspan='3'>Total Quote</td>
                    <td style='text-align:right'>${model.TotalAmount:N2}</td>
                </tr>
            </tbody>
        </table>

        {notesSection}

        <div class='valid-until'>
            This quote is valid until {model.ValidUntil:MMMM dd, yyyy}
        </div>

        <div class='footer'>
            <p>This quote is subject to vehicle availability and final confirmation.
               Prices may vary based on actual pickup/delivery locations.</p>
            <p>Questions? Reply to this email or call us. We're happy to help!</p>
        </div>
    </body>
    </html>
    """;
    }

}

public record QuoteHtmlModel(
    string QuoteNumber,
    string CustomerName,
    string CustomerEmail,
    string PickupLocation,
    string DeliveryLocation,
    double EstimatedMiles,
    bool IsEnclosed,
    decimal TotalAmount,
    string? Notes,
    DateTime CreatedAt,
    DateTime ValidUntil,
    List<QuoteVehicleModel> Vehicles
);

public record QuoteVehicleModel(string Make, string Model, int Year, string Type, bool IsRunning, decimal Price);
