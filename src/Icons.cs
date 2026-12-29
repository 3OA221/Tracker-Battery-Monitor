using System.Linq;

namespace TBM
{
    // Our own drawings, 24 x 24: name in the settings file, name on screen, filled shape, grey line behind it, mirrored or not.
    public static class Icons
    {
        public static readonly string[][] All = {
            new[] { "vive-tracker-3", "VIVE Tracker 3.0", "M8.31 6.59A3.7 3.7 0 0 1 15.69 6.59A9 9 0 0 0 19.74 13.61A3.7 3.7 0 0 1 16.05 20A9 9 0 0 0 7.95 20A3.7 3.7 0 0 1 4.26 13.61A9 9 0 0 0 8.31 6.59zM12 11.1a2.3 2.3 0 1 0 0 4.6a2.3 2.3 0 1 0 0-4.6z", "", "", "", "" },
            new[] { "vive-tracker-2", "VIVE Tracker 2.0", "M9.53 5.91A2.5 2.5 0 0 1 14.47 5.91A8 8 0 0 0 19.55 14.71A2.5 2.5 0 0 1 17.08 18.98A8 8 0 0 0 6.92 18.98A2.5 2.5 0 0 1 4.45 14.71A8 8 0 0 0 9.53 5.91z", "", "", "M12 10.2a3 3 0 1 0 0 6a3 3 0 1 0 0-6z", "#3FB0EA" },
            new[] { "vive-tracker", "VIVE Tracker 1.0", "M9.53 5.91A2.5 2.5 0 0 1 14.47 5.91A8 8 0 0 0 19.55 14.71A2.5 2.5 0 0 1 17.08 18.98A8 8 0 0 0 6.92 18.98A2.5 2.5 0 0 1 4.45 14.71A8 8 0 0 0 9.53 5.91z", "", "", "M12 10.2a3 3 0 1 0 0 6a3 3 0 1 0 0-6z", "#8D9299" },
            new[] { "vive-ultimate", "VIVE Ultimate Tracker", "M7.5 6H16.5A5 5 0 0 1 21.5 11V13A5 5 0 0 1 16.5 18H7.5A5 5 0 0 1 2.5 13V11A5 5 0 0 1 7.5 6zM7.6 9.8a2.2 2.2 0 1 0 0 4.4a2.2 2.2 0 1 0 0-4.4zM16.4 9.8a2.2 2.2 0 1 0 0 4.4a2.2 2.2 0 1 0 0-4.4z", "", "", "", "" },
            new[] { "tundra", "Tundra Tracker", "M12 4.2C15.6 4.2 20 13.3 20 16.2C20 18.8 16 19.8 12 19.8S4 18.8 4 16.2C4 13.3 8.4 4.2 12 4.2zM12 8a1.2 1.2 0 1 0 0 2.4a1.2 1.2 0 1 0 0-2.4zM8.7 14.5H15.3A1.1 1.1 0 0 1 15.3 16.7H8.7A1.1 1.1 0 0 1 8.7 14.5z", "", "", "", "" },
            new[] { "slimevr", "SlimeVR", "M8.5 5.5H15.5A3 3 0 0 1 18.5 8.5V15.5A3 3 0 0 1 15.5 18.5H8.5A3 3 0 0 1 5.5 15.5V8.5A3 3 0 0 1 8.5 5.5zM12 10.5a1.5 1.5 0 1 0 0 3a1.5 1.5 0 1 0 0-3z", "M1.5 9.5H5M1.5 14.5H5M19 9.5H22.5M19 14.5H22.5", "", "", "" },
            new[] { "haritorax", "HaritoraX", "M7.5 7H16.5A2.5 2.5 0 0 1 19 9.5V14.5A2.5 2.5 0 0 1 16.5 17H7.5A2.5 2.5 0 0 1 5 14.5V9.5A2.5 2.5 0 0 1 7.5 7zM8.5 11.1H12.5A.9 .9 0 0 1 12.5 12.9H8.5A.9 .9 0 0 1 8.5 11.1zM15.8 11.05a0.95 0.95 0 1 0 0 1.9a0.95 0.95 0 1 0 0-1.9z", "M1.5 12H4.5M19.5 12H22.5", "", "", "" },
            new[] { "pico-motion", "PICO Motion Tracker", "M12 5.4a6.6 6.6 0 1 0 0 13.2a6.6 6.6 0 1 0 0-13.2zM9 11.1H15A.9 .9 0 0 1 15 12.9H9A.9 .9 0 0 1 9 11.1z", "M1.5 9.5C3 9.2 4 9 5 8.8M1.5 14.5C3 14.8 4 15 5 15.2M22.5 9.5C21 9.2 20 9 19 8.8M22.5 14.5C21 14.8 20 15 19 15.2", "", "", "" },
            new[] { "index-left", "Valve Index, left", "M6.8 11.17A4.8 4.8 0 1 1 12.2 11.17V18.8A2.7 2.7 0 0 1 6.8 18.8zM9.5 5.2a1.9 1.9 0 1 0 0 3.8a1.9 1.9 0 1 0 0-3.8z", "M14.6 9C18.2 9.6 19.6 11.6 19.6 14.2S18 18.6 13.4 19.2", "mirrored", "", "" },
            new[] { "index-right", "Valve Index, right", "M6.8 11.17A4.8 4.8 0 1 1 12.2 11.17V18.8A2.7 2.7 0 0 1 6.8 18.8zM9.5 5.2a1.9 1.9 0 1 0 0 3.8a1.9 1.9 0 1 0 0-3.8z", "M14.6 9C18.2 9.6 19.6 11.6 19.6 14.2S18 18.6 13.4 19.2", "", "", "" },
            new[] { "vive-wand", "VIVE Wand", "M12 1.8C15.6 1.8 18.6 3.7 18.6 6.3C18.6 8.5 16.6 9.9 14.6 10.5V19.7A2.6 2.6 0 0 1 9.4 19.7V10.5C7.4 9.9 5.4 8.5 5.4 6.3C5.4 3.7 8.4 1.8 12 1.8zM12 4.3C10 4.3 8.3 5.1 8.3 6.2S10 8.1 12 8.1S15.7 7.3 15.7 6.2S14 4.3 12 4.3zM12 12.1a1.5 1.5 0 1 0 0 3a1.5 1.5 0 1 0 0-3z", "", "", "", "" },
            new[] { "frame-left", "Steam Frame, left", "M8.2 3.5H13.8A4.2 4.2 0 0 1 18 7.7C18 11 16.4 13 15.5 15.8L14.3 19.7A2.45 2.45 0 0 1 9.5 18.7L9.8 14.9C7.3 14.3 5 12 5 8.2C5 5.4 6.3 3.5 8.2 3.5zM9.2 6.5a1.9 1.9 0 1 0 0 3.8a1.9 1.9 0 1 0 0-3.8zM13.7 8.6H14.9V9.9H16.2V11.1H14.9V12.4H13.7V11.1H12.4V9.9H13.7z", "", "", "", "" },
            new[] { "frame-right", "Steam Frame, right", "M8.2 3.5H13.8A4.2 4.2 0 0 1 18 7.7C18 11 16.4 13 15.5 15.8L14.3 19.7A2.45 2.45 0 0 1 9.5 18.7L9.8 14.9C7.3 14.3 5 12 5 8.2C5 5.4 6.3 3.5 8.2 3.5zM9.2 6.5a1.9 1.9 0 1 0 0 3.8a1.9 1.9 0 1 0 0-3.8zM13.7 8.6H14.9V9.9H16.2V11.1H14.9V12.4H13.7V11.1H12.4V9.9H13.7z", "", "mirrored", "", "" },
            new[] { "touch-left", "Quest Touch, left", "M9.2 6.6A5.2 5.2 0 0 1 14.4 11.8C14.4 13.9 13.5 15.1 12.7 16.6L10.9 20.1A2.55 2.55 0 0 1 6.2 18.2L6.7 16.5C5.2 15.7 4 14 4 11.8A5.2 5.2 0 0 1 9.2 6.6zM7.7 9.7a1.6 1.6 0 1 0 0 3.2a1.6 1.6 0 1 0 0-3.2zM11.4 9.35a0.85 0.85 0 1 0 0 1.7a0.85 0.85 0 1 0 0-1.7zM11.6 12.05a0.85 0.85 0 1 0 0 1.7a0.85 0.85 0 1 0 0-1.7z", "M6 5.6C8.2 2.6 13.3 1.9 16.6 5.2S19.5 13 16.8 15.4", "mirrored", "", "" },
            new[] { "touch-right", "Quest Touch, right", "M9.2 6.6A5.2 5.2 0 0 1 14.4 11.8C14.4 13.9 13.5 15.1 12.7 16.6L10.9 20.1A2.55 2.55 0 0 1 6.2 18.2L6.7 16.5C5.2 15.7 4 14 4 11.8A5.2 5.2 0 0 1 9.2 6.6zM7.7 9.7a1.6 1.6 0 1 0 0 3.2a1.6 1.6 0 1 0 0-3.2zM11.4 9.35a0.85 0.85 0 1 0 0 1.7a0.85 0.85 0 1 0 0-1.7zM11.6 12.05a0.85 0.85 0 1 0 0 1.7a0.85 0.85 0 1 0 0-1.7z", "M6 5.6C8.2 2.6 13.3 1.9 16.6 5.2S19.5 13 16.8 15.4", "", "", "" },
        };

        // The chosen icon, or the one that fits the model's name in SteamVR.
        public static string[] For(Saved d) { return All.FirstOrDefault(i => i[0] == d.Icon) ?? All.First(i => i[0] == Auto(d.Model ?? "")); }

        public static string Auto(string model)
        {
            string m = model.ToLowerInvariant();
            if (m.Contains("index")) return m.Contains("left") ? "index-left" : "index-right";
            if (m.Contains("frame")) return m.Contains("left") ? "frame-left" : "frame-right";
            if (m.Contains("(left")) return "touch-left";
            if (m.Contains("(right")) return "touch-right";
            if (m.Contains("controller")) return "vive-wand";
            if (m.Contains("tundra")) return "tundra";
            if (m.Contains("ultimate")) return "vive-ultimate";
            if (m.Contains("haritora")) return "haritorax";
            if (m.Contains("pico motion")) return "pico-motion";
            if (m.Contains("tracker pro") || m.Contains("tracker 2.0")) return "vive-tracker-2";
            if (m.Contains("slime")) return "slimevr";
            return (m.Contains("vive tracker") || m.Contains("vive. tracker")) && !m.Contains("3.0") ? "vive-tracker" : "vive-tracker-3";
        }
    }
}
