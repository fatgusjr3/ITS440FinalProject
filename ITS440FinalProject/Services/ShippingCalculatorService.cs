
using System.Globalization;
using System.Text.Json;

namespace ITS440FinalProject.Services
{
    public class ShippingCalculatorService
    {
        private const double OriginLatitude = 41.5834;
        private const double OriginLongitude = -87.4630;
        private const double EarthRadiusMiles = 3958.8;

        private static readonly HttpClient httpClient = new();

        static ShippingCalculatorService()
        {
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
                "ITS440FinalProject/1.0");
        }

        private async Task<(double Latitude, double Longitude)>
            GetCoordinatesAsync(string destination)
        {
            string url =
                "https://nominatim.openstreetmap.org/search" +
                $"?q={Uri.EscapeDataString(destination)}" +
                "&format=jsonv2&limit=1&countrycodes=us";

            using var response = await httpClient.GetAsync(url);

            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();

            using JsonDocument document = JsonDocument.Parse(json);

            var results = document.RootElement;

            if (results.GetArrayLength() == 0)
            {
                throw new ArgumentException(
                    "Location not found. Please include city and state.");
            }

            var location = results[0];

            double latitude = double.Parse(
                location.GetProperty("lat").GetString()!,
                CultureInfo.InvariantCulture);

            double longitude = double.Parse(
                location.GetProperty("lon").GetString()!,
                CultureInfo.InvariantCulture);

            return (latitude, longitude);
        }

        public async Task<double> CalculateDistanceAsync(
            string destination)
        {
            if (string.IsNullOrWhiteSpace(destination))
            {
                throw new ArgumentException(
                    "Please enter a delivery destination.");
            }

            var coordinates = await GetCoordinatesAsync(destination);

            return HaversineDistance(
                OriginLatitude,
                OriginLongitude,
                coordinates.Latitude,
                coordinates.Longitude);
        }

        private double HaversineDistance(
            double lat1,
            double lon1,
            double lat2,
            double lon2)
        {
            double latitudeDifference =
                ToRadians(lat2 - lat1);

            double longitudeDifference =
                ToRadians(lon2 - lon1);

            double a =
                Math.Pow(Math.Sin(latitudeDifference / 2), 2) +
                Math.Cos(ToRadians(lat1)) *
                Math.Cos(ToRadians(lat2)) *
                Math.Pow(Math.Sin(longitudeDifference / 2), 2);

            double c = 2 * Math.Atan2(
                Math.Sqrt(a),
                Math.Sqrt(1 - a));

            return EarthRadiusMiles * c;
        }

        private double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }

        public string GetShippingEstimate(double miles)
        {
            if (miles <= 25)
                return "Same Day";

            if (miles <= 75)
                return "1 Day";

            if (miles <= 150)
                return "1–2 Days";

            if (miles <= 300)
                return "2 Days";

            if (miles <= 500)
                return "2–3 Days";

            if (miles <= 750)
                return "3–4 Days";

            return "4–5 Days";
        }

        public async Task<string> CalculateDeliveryEstimateAsync(
            string destination)
        {
            double distance = await CalculateDistanceAsync(destination);

            return GetShippingEstimate(distance);
        }
    }
}
