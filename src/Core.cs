using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace TBM
{
    // What is kept per device in TrackerBatteryMonitor.json. Empty means: worked out by the app.
    public class Saved
    {
        [ScriptIgnore] public string Limits; // read again at every start
        public string Name, Icon, Model, Made, Dongle, Firmware, LevelAt;
        public int? Life, Take, Shut, Level; // Life and Shut: typed by the user, Life until it is measured. Take: no longer typed, but a saved one counts until the app has measured its own
        public bool OnCable; // at the last reading
        public int? OwnLife, OwnTake, OwnShut, DrainLevel, ChargeLevel; public string LifeAt, DrainAt, ChargeAt; public bool DrainOnCable; // see Own
        [ScriptIgnore] public bool MadeRead; // the date comes from the device itself, so it is not editable
    }

    public class Store
    {
        public bool ToFull, FullAt; // what a click on the last column's name chose: the time to full while playing, the time of day while charging
        public bool Notify = true, Asked; // Asked: the pop-up about the notification has been shown
        public double? Left, Top, DetailsLeft, DetailsTop; // where the windows were
        public Dictionary<string, Saved> Devices = new Dictionary<string, Saved>();

        public static Store Load(string path)
        {
            if (!File.Exists(path)) return new Store();
            string text = File.ReadAllText(path); // not in the try: a file that can't be read at all must not be replaced
            try
            {
                Store s = new JavaScriptSerializer().Deserialize<Store>(text);
                if (s != null && s.Devices != null && !s.Devices.ContainsValue(null))
                {
                    foreach (Saved d in s.Devices.Values) { Own.Follow(d, DateTime.Now); if (d.OwnLife.HasValue && d.LifeAt == null) d.Life = null; } // 1.0 let a typed time hide the measured one
                    return s;
                }
            }
            catch (Exception) { } // a value of the wrong kind throws nearly anything
            File.Copy(path, path + ".bad", true); // never overwrite a file we could not read
            return new Store();
        }

        public void Save(string path)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(this), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }
    }

    public class Session
    {
        public string Dongle; public DateTime Start, End; public bool Open;
        public DateTime LogFrom; public List<DateTime[]> On = new List<DateTime[]>(); // every time it was connected since the log begins

        public double Played(DateTime from, DateTime to) { return On.Sum(o => Math.Max(0, ((o[1] < to ? o[1] : to) - (o[0] > from ? o[0] : from)).TotalMinutes)); }
    }

    public class Reading { public int Level; public bool Charging; public string Firmware; }

    public class Status
    {
        public int? Level; public bool Charging, Estimated, Busy;
        public bool Full { get { return Charging && Level >= Calc.FullAt; } }
        public bool Low { get { return Level.HasValue && !Charging && Level <= 20; } }
    }

    public static class Calc
    {
        public const int FullAt = 97;

        // Where it shuts off. New devices hold out until 5 to 7%. After a few years trackers give up around 15% and controllers around 13%.
        public static int Shut(Saved d, DateTime now)
        {
            if (d.Shut.HasValue) return d.Shut.Value;
            DateTime? made = Made(d);
            return !made.HasValue || Years(made.Value, now) < 3 || Swaps(d) ? 6 : Reader.IsTracker(d) ? 15 : 13;
        }

        class New { public string Name, Icon; public int Life, Wear, Charge, Holds; public bool AA; }
        // Minutes a full charge lasts when new, minutes lost per year, minutes from 0 to 100% on a PC if the maker says so, and the mAh its battery holds if that is known. First match on the model's name wins.
        // Wear is worked out from our own two kinds of devices: 4% a year for trackers, less for the Index. The rest borrows the 4%.
        static readonly New[] Specs = {
            new New { Name = "tracker 3.0", Icon = "vive-tracker-3", Life = 450, Wear = 18, Holds = 740 }, // HTC: up to 7.5 h, 740 mAh
            new New { Name = "ultimate", Icon = "vive-ultimate", Life = 420, Wear = 17, Charge = 192 },  // HTC: up to 7 h, 3.2 h on 5 V 1 A
            new New { Name = "vive tracker", Icon = "vive-tracker-2", Life = 240, Wear = 10, Charge = 180 }, // HTC on the 2.0: 4 h, 3 h on a PC. The 1.0 has the same battery
            new New { Name = "vive. tracker", Icon = "vive-tracker", Life = 240, Wear = 10, Charge = 180 },
            new New { Name = "tundra", Icon = "tundra", Life = 540, Wear = 22 },                         // Tundra's manual: 9 h on average
            new New { Name = "slime", Icon = "slimevr", Life = 750, Wear = 30 },                         // SlimeVR: 10 to 15 h
            new New { Name = "haritora", Icon = "haritorax", Life = 3000, Wear = 120 },                  // Shiftall on the HaritoraX 2: 50 h without its LiDAR
            new New { Name = "pico motion", Icon = "pico-motion", Life = 1500, Wear = 60, Holds = 220 }, // PICO: 25 h, 220 mAh
            new New { Name = "index", Icon = "index-", Life = 420, Wear = 7, Holds = 1100 },             // Valve: 7+ h. iFixit: 1100 mAh
            new New { Name = "vive controller", Icon = "vive-wand", Life = 360, Wear = 14, Holds = 960 }, // shops and iFixit: about 6 h, 960 mAh
            new New { Name = "vive. controller", Life = 360, Wear = 14, Holds = 960 },
            new New { Name = "frame", Icon = "frame-", Life = 2400, AA = true },                         // Valve: about 40 h on one AA
            new New { Name = "quest pro" },                                                              // built-in battery, not looked up
            new New { Name = "quest", Icon = "touch-", Life = 1800, AA = true } };                       // reviews: about 30 h on one AA
        // By the model's name, or by the icon you chose when the name says nothing.
        static New Find(Saved d)
        {
            New n = d.Model == null ? null : Specs.FirstOrDefault(x => d.Model.ToLowerInvariant().Contains(x.Name));
            return n ?? (d.Icon == null ? null : Specs.FirstOrDefault(x => x.Icon != null && d.Icon.StartsWith(x.Icon)));
        }

        public static bool Spec(Saved d, out int fresh, out int wear)
        {
            New n = Find(d); fresh = n == null ? 0 : n.Life; wear = n == null ? 0 : n.Wear;
            return fresh > 0;
        }

        // Runs on an AA battery, so there is nothing to charge.
        public static bool Swaps(Saved d) { New n = Find(d); return n != null && n.AA; }

        public static string Type(Saved d) { New n = Find(d); return n == null ? null : n.AA ? "AA, replaceable" : "Lithium-ion"; }
        public static int? Holds(Saved d) { New n = Find(d); return n == null || n.Holds == 0 ? (int?)null : n.Holds; }

        public static DateTime? Made(Saved d)
        {
            DateTime t;
            return DateTime.TryParseExact(d.Made, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out t) ? t : (DateTime?)null;
        }

        public static double Years(DateTime made, DateTime now) { return Math.Max(0.25, (now - made).TotalDays / 365.25); }

        public static int Five(double m) { return (int)Math.Round(m / 5) * 5; }

        public static int Life(Saved d, DateTime now)
        {
            if (d.Life.HasValue || d.OwnLife.HasValue) return d.Life ?? d.OwnLife.Value;
            int fresh, wear;
            if (!Spec(d, out fresh, out wear)) return 360;
            DateTime? made = Made(d);
            return made.HasValue ? Math.Max(60, Five(fresh - wear * Years(made.Value, now))) : fresh;
        }

        // From where it shuts off to 100%. Measured on four VIVE Trackers 3.0 on a PC: 1% in 1.35 minutes.
        public static int Take(Saved d, DateTime now) { return d.OwnTake ?? d.Take ?? Five((100 - Shut(d, now)) * PerPoint(d)); }
        static double PerPoint(Saved d) { New n = Find(d); return n == null || n.Charge == 0 ? 1.35 : n.Charge / 100.0; }

        public static double? LossPerYear(Saved d, DateTime now)
        {
            int fresh, wear; DateTime? made = Made(d);
            if (!made.HasValue || !Spec(d, out fresh, out wear) || (now - made.Value).TotalDays < 365) return null;
            return Math.Max(0, fresh - Life(d, now)) / Years(made.Value, now);
        }

        public static int Left(int level, int life, int shut) { return (int)Math.Round(Math.Max(0, level - shut) * life / (100.0 - shut)); }
        public static int ToFull(int level, int take, int shut) { return (int)Math.Round((100 - level) * take / (100.0 - shut)); }
        // The time of day it runs out or is full, to 5 minutes, the way Windows shows its clock, with a small am and pm. Only the weekday if that is a day or more away.
        public static string Until(DateTime now, int minutes)
        {
            if (minutes == 0) return "Now";
            DateTime t = now.AddMinutes(minutes + 2.5); t = t.AddTicks(-(t.Ticks % TimeSpan.FromMinutes(5).Ticks));
            return minutes >= 1440 ? t.ToString("ddd", CultureInfo.InvariantCulture) : t.ToString("t", CultureInfo.CurrentCulture).ToLower();
        }
        public static string Time(int minutes) { return minutes / 60 + "h " + (minutes % 60).ToString("00") + "m"; }

        // Controllers on charge-only cables cannot be read. Assumes 100% at the start of the last session, unless the app
        // read a real level during it, and that they were plugged in together with the trackers.
        public static int Estimate(Session s, int? level, DateTime? levelAt, DateTime plugged, DateTime now, int life, int take, int shut)
        {
            double at = 100; DateTime from = s.Start;
            if (level.HasValue && levelAt >= s.Start && levelAt <= s.End) { at = level.Value; from = levelAt.Value; }
            at = Math.Max(Math.Min(at, shut), at - (s.End - from).TotalMinutes * (100 - shut) / life);
            DateTime start = plugged > s.End ? plugged : s.End;
            return (int)Math.Min(100, at + Math.Max(0, (now - start).TotalMinutes) * (100 - shut) / take);
        }
    }

    // Our own measurements. Every real reading comes by here before it is stored.
    // Playtime: the level before or during a session, the level when it is back on the cable, and how long SteamVR's log says it was connected in between.
    // Charging: two levels during the same charge.
    public static class Own
    {
        public static string Text(DateTime t) { return t.ToString("s", CultureInfo.InvariantCulture); }
        public static DateTime? Time(string s) { DateTime t; return DateTime.TryParseExact(s, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out t) ? t : (DateTime?)null; }

        // Measured times run from 100% to where it shuts off, so they change along with that point.
        public static void Follow(Saved s, DateTime now)
        {
            int shut = Calc.Shut(s, now), was = s.OwnShut ?? (!s.Shut.HasValue && shut == 13 ? 6 : shut); // 1.0 didn't keep it and took 6% for every controller
            s.OwnShut = shut; if (was == shut) return;
            if (s.OwnLife.HasValue) s.OwnLife = Calc.Five(s.OwnLife.Value * (100.0 - shut) / (100 - was));
            if (s.OwnTake.HasValue) s.OwnTake = Calc.Five(s.OwnTake.Value * (100.0 - shut) / (100 - was));
        }

        public static void Learn(Saved s, Reading r, DateTime now, DateTime? plugged, Session log)
        {
            Follow(s, now);
            bool missed = Missed(s, r, now, plugged, log); if (!missed) Playtime(s, r, now, plugged, log);
            if (missed || r.Charging || !s.DrainLevel.HasValue || s.DrainOnCable || r.Level > s.DrainLevel || (log != null && Time(s.DrainAt) < log.Start)) { s.DrainLevel = r.Level; s.DrainAt = Text(now); s.DrainOnCable = r.Charging; }
            Charge(s, r, now, plugged);
        }

        // Whether this session had a break in which it may have been charged unseen: the app wasn't there right before and after it, or the level went up.
        static bool Missed(Saved s, Reading r, DateTime now, DateTime? plugged, Session log)
        {
            DateTime? seen = Time(s.LevelAt) ?? Time(s.DrainAt); if (log == null || !seen.HasValue) return false;
            DateTime end = r.Charging && plugged.HasValue ? plugged.Value : now;
            return log.On.Zip(log.On.Skip(1), (a, b) => a[0] >= log.Start && b[0] > seen && b[0] <= end && (b[0] - a[1]).TotalMinutes > 10
                && (r.Level > s.Level + 2 || (a[1] - seen.Value).TotalMinutes > 5 || (now - b[0]).TotalMinutes > 5)).Any(x => x);
        }

        static void Playtime(Saved s, Reading r, DateTime now, DateTime? plugged, Session log)
        {
            DateTime? at = Time(s.DrainAt);
            if (log == null || !at.HasValue || !s.DrainLevel.HasValue || log.LogFrom > at || log.Played(at.Value, log.Start) > 0) return; // only the last session, others may have a charge in between
            int shut = Calc.Shut(s, now); double perMinute = (100.0 - shut) / Calc.Take(s, now), from = s.DrainLevel.Value, to = r.Level; DateTime end = now;
            if (r.Charging)
            {
                if (!plugged.HasValue || plugged <= at || r.Level >= Calc.FullAt) return;
                end = plugged.Value; to -= (now - end).TotalMinutes * perMinute;
            }
            // shortcut: unless the app saw it leave, assumes it stayed on the cable until the session began. Opening the app once while playing makes it exact.
            if (s.DrainOnCable) { if (log.Start < at) return; from = Math.Min(100, from + (log.Start - at.Value).TotalMinutes * perMinute); }
            double played = log.Played(at.Value, end), drop = from - to;
            if (played < 20 || drop < 10) return;
            int fresh, wear, life = Calc.Five(played * (100 - shut) / drop); bool known = Calc.Spec(s, out fresh, out wear);
            if (life < (known ? fresh * 0.3 : 60) || life > (known ? fresh * 1.2 : 1440)) return; // a charge nobody saw
            s.OwnLife = life;
            if (!(Time(s.LifeAt) >= log.Start)) s.Life = null; // a typed time makes way, unless it corrects this very session
        }

        static void Charge(Saved s, Reading r, DateTime now, DateTime? plugged)
        {
            if (!r.Charging) { s.ChargeLevel = null; s.ChargeAt = null; return; }
            DateTime? at = Time(s.ChargeAt), last = Time(s.LevelAt);
            bool same = at.HasValue && s.ChargeLevel <= r.Level && (plugged.HasValue ? plugged <= at : s.OnCable && last.HasValue && (now - last.Value).TotalMinutes < 5);
            if (!same) { s.ChargeLevel = r.Level; s.ChargeAt = Text(now); return; }
            int rise = r.Level - s.ChargeLevel.Value, used = 100 - Calc.Shut(s, now);
            if (rise < 15 || r.Level > 95) return;
            int take = Calc.Five((now - at.Value).TotalMinutes * used / rise);
            if (take >= used * 0.6 && take <= used * 3) s.OwnTake = take; // slower means the PC was asleep in between
        }
    }

    // True once, when every tracker on USB has reached FullAt after at least one of them was seen below it.
    public class ChargeWatch
    {
        bool waiting, told; int count;
        public bool Update(ICollection<int> levels)
        {
            bool fewer = levels.Count < count; count = levels.Count; // unplugging the last one that was charging doesn't make them all charged
            if (levels.Count == 0) { waiting = told = false; return false; }
            if (levels.Any(l => l < (told ? Calc.FullAt - 3 : Calc.FullAt))) { waiting = true; told = false; return false; } // a full one may drop a little on the cable
            bool fire = waiting && !fewer; waiting = false; told |= fire; return fire;
        }
    }

    public static class Source
    {
        static readonly Regex Serial = new Regex("^LHR-[0-9A-F]{8}$");
        static readonly Regex Battery = new Regex(@"battery\s*(?:\([^)]*\))?\s*:\s*(\d{1,3})");
        static readonly Regex Firmware = new Regex(@"Firmware Version \d+ \S+ (\d{4}-\d{2})-\d{2}");
        static readonly Regex Event = new Regex(@"^\w{3} (\w{3} +\d+ \d{4} \d\d:\d\d:\d\d)\S* .*?(LHR-[0-9A-F]{8}): (Connected to|Disconnected from) receiver (\w+)");
        static readonly Regex Stamp = new Regex(@"^\w{3} (\w{3} +\d+ \d{4} \d\d:\d\d:\d\d)");

        public static string Runtime, Config, Log;

        public static bool Find()
        {
            try
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"openvr\openvrpaths.vrpath");
                var j = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(File.ReadAllText(p));
                if (j == null) return false; // an empty file
                Runtime = First(j, "runtime"); Config = First(j, "config"); Log = First(j, "log");
                return File.Exists(ConsolePath);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
        }

        static string First(Dictionary<string, object> j, string key)
        {
            object v; object[] a = j.TryGetValue(key, out v) ? v as object[] : null;
            return a == null ? "" : a.OfType<string>().FirstOrDefault(Directory.Exists) ?? "";
        }

        static string ConsolePath { get { return Path.Combine(Runtime, @"tools\lighthouse\bin\win64\lighthouse_console.exe"); } }

        // Model and factory date of every device SteamVR has ever used on this PC, also long gone ones. Others gets the headsets.
        public static Dictionary<string, Saved> Known(ICollection<string> others = null)
        {
            var found = new Dictionary<string, Saved>();
            string root = Path.Combine(Config, "lighthouse");
            if (!Directory.Exists(root)) return found;
            foreach (string dir in Directory.GetDirectories(root, "lhr-*"))
            {
                try
                {
                    var j = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(File.ReadAllText(Path.Combine(dir, "config.json")));
                    if (j == null) continue; // an empty file
                    string cls = Text(j, "device_class"), id = Text(j, "device_serial_number"), made = Text(j, "htcComposeTime");
                    if (!Serial.IsMatch(id)) continue;
                    if (cls != "controller" && cls != "generic_tracker") { if (others != null) others.Add(id); continue; }
                    found[id] = new Saved { Model = Model(Text(j, "model_number")), Made = made.Length >= 10 && Calc.Made(new Saved { Made = made.Substring(0, 10) }).HasValue ? made.Substring(0, 10) : null, Limits = Limits(j) };
                }
                catch (IOException) { }
                catch (ArgumentException) { }
                catch (InvalidCastException) { }
            }
            return found;
        }

        static string Text(Dictionary<string, object> j, string key) { object v; return j.TryGetValue(key, out v) ? v as string ?? "" : ""; }

        static string Limits(Dictionary<string, object> j)
        {
            object f, ma, mv; var c = j.TryGetValue("firmware_config", out f) ? f as Dictionary<string, object> : null;
            return c != null && c.TryGetValue("charge_current_ma", out ma) && c.TryGetValue("charge_voltage_limit_mv", out mv) && ma is int && mv is int ? ma + " mA, " + ((int)mv / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + " V" : null;
        }

        public static string Model(string raw)
        {
            if (raw == "") return null; // keeps the one already known
            if (raw.Contains("Knuckles")) return "Valve Index controller, " + (raw.Contains("Left") ? "left" : "right");
            return raw.EndsWith(" MV") ? raw.Substring(0, raw.Length - 3) : raw;
        }

        // Last session and dongle of every device, from SteamVR's own log.
        public static Dictionary<string, Session> Sessions(bool running)
        {
            var lines = new List<string>();
            foreach (string name in new[] { "vrserver.previous.txt", "vrserver.txt" })
            {
                string p = Path.Combine(Log, name);
                if (!File.Exists(p)) continue;
                using (var r = new StreamReader(new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
                    for (string l; (l = r.ReadLine()) != null; ) lines.Add(l);
            }
            return ParseLog(lines, running, DateTime.Now);
        }

        public static Dictionary<string, Session> ParseLog(IEnumerable<string> lines, bool running, DateTime now)
        {
            var all = new Dictionary<string, Session>(); DateTime last = DateTime.MinValue, first = DateTime.MinValue;
            foreach (string l in lines)
            {
                Match m = Stamp.Match(l); DateTime t;
                if (!m.Success || !When(m.Groups[1].Value, out t)) continue;
                // A log that was cut off: whatever was still connected ended with its last line.
                if ((t - last).TotalMinutes > 60 || l.Contains("] - //====")) Close(all, last); // or SteamVR was started again after a crash
                last = t; if (first == DateTime.MinValue) first = t;
                m = Event.Match(l);
                if (!m.Success) continue;
                string id = m.Groups[2].Value; Session s; all.TryGetValue(id, out s);
                if (m.Groups[3].Value == "Connected to")
                {
                    if (s == null || (!s.Open && (t - s.End).TotalMinutes > 60)) all[id] = s = new Session { Start = t, LogFrom = first, On = s == null ? new List<DateTime[]>() : s.On };
                    if (!s.Open) s.On.Add(new[] { t, t });
                    s.Open = true; s.End = t; s.Dongle = m.Groups[4].Value;
                }
                else if (s != null) { s.Open = false; s.End = s.On.Last()[1] = t; } // also after a quiet log: it was connected until now
            }
            if (!running) Close(all, last);
            foreach (Session s in all.Values) if (s.Open) s.End = s.On.Last()[1] = now;
            return all;
        }

        static void Close(Dictionary<string, Session> all, DateTime t) { foreach (Session s in all.Values) if (s.Open) { s.Open = false; s.End = s.On.Last()[1] = t; } }

        static bool When(string s, out DateTime t)
        {
            return DateTime.TryParseExact(Regex.Replace(s, " +", " "), "MMM d yyyy HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out t);
        }

        // Devices on a USB cable and when they were plugged in, if Windows says so.
        public static Dictionary<string, DateTime?> Usb()
        {
            var found = new Dictionary<string, DateTime?>();
            using (var q = new ManagementObjectSearcher("SELECT DeviceID FROM Win32_PnPEntity WHERE DeviceID LIKE 'USB\\\\VID_28DE%LHR-%'"))
            using (var list = q.Get())
                foreach (ManagementObject o in list)
                    using (o)
                    {
                        string id = ((string)o["DeviceID"]).Split('\\').Last().ToUpperInvariant();
                        if (Serial.IsMatch(id)) found[id] = Arrival(o);
                    }
            return found;
        }

        static DateTime? Arrival(ManagementObject o)
        {
            try
            {
                var a = new object[] { new[] { "DEVPKEY_Device_LastArrivalDate" }, null };
                o.InvokeMethod("GetDeviceProperties", a);
                object data = ((ManagementBaseObject[])a[1])[0]["Data"];
                return ManagementDateTimeConverter.ToDateTime((string)data);
            }
            catch (Exception) { return null; }
        }

        static readonly List<Process> running = new List<Process>(); static bool stopped; public static bool Blocked;
        // Closing the app in the middle of reading leaves nothing behind.
        public static void Stop() { lock (running) { stopped = true; foreach (Process p in running) try { p.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { } } }

        // Valve's console, without a window. Asks again until the tracker answers: the first answer can come late.
        public static Reading Usb(string id)
        {
            if (!Serial.IsMatch(id)) return null;
            var output = new StringBuilder();
            using (var p = new Process())
            {
                p.StartInfo = new ProcessStartInfo(ConsolePath, "/serial " + id) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
                DataReceivedEventHandler add = (s, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
                p.OutputDataReceived += add; p.ErrorDataReceived += add;
                lock (running)
                {
                    if (stopped) return null;
                    try { p.Start(); Blocked = false; } catch (System.ComponentModel.Win32Exception) { Blocked = true; return null; } // an antivirus, or SteamVR is updating
                    running.Add(p);
                }
                p.BeginOutputReadLine(); p.BeginErrorReadLine();
                Reading r = null;
                try
                {
                    for (int i = 0; i < 30 && r == null && !p.HasExited; i++)
                    {
                        p.StandardInput.WriteLine("battery"); p.StandardInput.Flush();
                        Thread.Sleep(400);
                        lock (output) r = ParseConsole(output.ToString());
                    }
                    p.StandardInput.WriteLine("quit"); p.StandardInput.Close();
                }
                catch (IOException) { } // the console closed by itself
                lock (running) running.Remove(p);
                if (!p.WaitForExit(3000)) try { p.Kill(); } catch (InvalidOperationException) { } // it just closed
                return r;
            }
        }

        public static Reading ParseConsole(string text)
        {
            Match b = Battery.Match(text), f = Firmware.Match(text);
            if (!b.Success) return null;
            return new Reading { Level = Math.Min(100, int.Parse(b.Groups[1].Value)), Charging = true, Firmware = f.Success ? f.Groups[1].Value : null };
        }

        public static bool SteamVRRunning { get { Process[] p = Process.GetProcessesByName("vrserver"); foreach (Process x in p) x.Dispose(); return p.Length > 0; } }

        // Asks a running SteamVR and leaves again at once. Never starts it.
        public static Dictionary<string, Reading> SteamVR(Dictionary<string, Saved> models)
        {
            var found = new Dictionary<string, Reading>();
            if (!SteamVRRunning || Vr.Open(Runtime) != 0) return found; // for example no headset
            try
            {
                for (uint i = 0; i < 64; i++)
                {
                    float level;
                    if (!Vr.IsHandheld(i) || !Vr.Battery(i, out level)) continue;
                    string id = Vr.Text(i, Vr.Serial);
                    if (id == "") continue;
                    models[id] = new Saved { Model = Model(Vr.Text(i, Vr.ModelNumber)) };
                    found[id] = new Reading { Level = (int)Math.Round(Math.Max(0, Math.Min(1, level)) * 100), Charging = Vr.Charging(i) };
                }
            }
            finally { Vr.Close(); }
            return found;
        }

    }

    // The few calls the app needs from the openvr_api.dll that comes with SteamVR.
    // They sit at fixed places in the table of this version, and SteamVR keeps offering old versions.
    public static class Vr
    {
        public const int ModelNumber = 1001, Serial = 1002;
        const int Background = 3, IsCharging = 1011, BatteryLevel = 1012, Controller = 2, Tracker = 3;

        [DllImport("openvr_api", CallingConvention = CallingConvention.Cdecl)] static extern uint VR_InitInternal2(out int error, int kind, string info);
        [DllImport("openvr_api", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr VR_GetGenericInterface(string version, out int error);
        [DllImport("openvr_api", CallingConvention = CallingConvention.Cdecl)] static extern void VR_ShutdownInternal();

        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string path);

        delegate int ClassOf(uint device);
        [return: MarshalAs(UnmanagedType.I1)] delegate bool Connected(uint device);
        [return: MarshalAs(UnmanagedType.I1)] delegate bool GetBool(uint device, int property, out int error);
        delegate float GetFloat(uint device, int property, out int error);
        delegate uint GetText(uint device, int property, [Out] byte[] text, uint size, out int error);

        static IntPtr table;
        static Delegate At(int place, Type type) { return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table, place * IntPtr.Size), type); }

        // 0 when connected, otherwise SteamVR's error number.
        public static int Open(string runtime)
        {
            if (LoadLibrary(Path.Combine(runtime, @"bin\win64\openvr_api.dll")) == IntPtr.Zero) return -1;
            int error; VR_InitInternal2(out error, Background, "");
            if (error != 0) return error;
            table = VR_GetGenericInterface("FnTable:IVRSystem_026", out error);
            if (error == 0 && table != IntPtr.Zero) return 0;
            Close(); return error == 0 ? -1 : error;
        }
        public static void Close() { table = IntPtr.Zero; VR_ShutdownInternal(); }

        public static bool IsHandheld(uint i) { int c = ((ClassOf)At(20, typeof(ClassOf)))(i); return (c == Controller || c == Tracker) && ((Connected)At(21, typeof(Connected)))(i); }
        public static bool Charging(uint i) { int e; return ((GetBool)At(22, typeof(GetBool)))(i, IsCharging, out e) && e == 0; }
        public static bool Battery(uint i, out float level) { int e; level = ((GetFloat)At(23, typeof(GetFloat)))(i, BatteryLevel, out e); return e == 0; }
        public static string Text(uint i, int property) { int e; var b = new byte[256]; uint n = ((GetText)At(28, typeof(GetText)))(i, property, b, 256, out e); return e == 0 && n > 1 ? Encoding.UTF8.GetString(b, 0, (int)n - 1) : ""; }
    }

    // One round of reading. Progress is called on a background thread as each device answers.
    public class Reader
    {
        public Store Store = new Store();
        public Dictionary<string, Session> Sessions = new Dictionary<string, Session>();
        public Dictionary<string, Status> Status = new Dictionary<string, Status>();
        public List<int> OnUsb = new List<int>();
        List<string> before = new List<string>(); // on USB in the last round
        public string Doing = "Reading…"; // for the bottom bar
        public readonly object Gate = new object(); // held for every change to the three dictionaries

        public void Learn(string id, Saved news)
        {
            Saved s;
            if (!Store.Devices.TryGetValue(id, out s)) Store.Devices[id] = s = new Saved();
            s.Model = news.Model ?? s.Model; if (news.Made != null) { s.Made = news.Made; s.MadeRead = true; } s.Limits = news.Limits ?? s.Limits;
        }

        // At the start: drops devices that were never seen nor changed by the user, and reads the rest again.
        public void Clean(Dictionary<string, Saved> known)
        {
            foreach (string id in Store.Devices.Keys.ToList())
            {
                Saved s = Store.Devices[id], k; known.TryGetValue(id, out k);
                bool typed = s.Name != null || s.Icon != null || s.Shut.HasValue || s.Life.HasValue || s.Take.HasValue || (s.Made != null && (k == null || k.Made == null));
                if (s.LevelAt == null && s.Dongle == null && !typed) Store.Devices.Remove(id); else if (k != null) Learn(id, k);
            }
        }

        public void Round(Action progress)
        {
            bool running = Source.SteamVRRunning;
            Dictionary<string, Session> sessions = Source.Sessions(running);
            var models = new Dictionary<string, Saved>();
            Dictionary<string, Reading> live = Source.SteamVR(models);
            Dictionary<string, DateTime?> usb = Source.Usb();
            var headsets = new List<string>(); Dictionary<string, Saved> known = Source.Known(headsets);
            foreach (string id in headsets) { usb.Remove(id); before.Remove(id); } // they are on USB with the same kind of serial
            DateTime now = DateTime.Now;
            lock (Gate)
            {
                foreach (string id in headsets) { Store.Devices.Remove(id); Status.Remove(id); } // plugged in before SteamVR knew what it was
                Sessions = sessions; Doing = Say(running, live.Count, usb.Keys.Count(id => !live.ContainsKey(id)));
                foreach (var k in known) if (sessions.ContainsKey(k.Key) || live.ContainsKey(k.Key) || usb.ContainsKey(k.Key)) Learn(k.Key, k.Value); // only what was really there
                foreach (var m in models) Learn(m.Key, m.Value);
                foreach (string id in usb.Keys) Learn(id, new Saved());
                foreach (var s in sessions) if (Store.Devices.ContainsKey(s.Key)) Store.Devices[s.Key].Dongle = s.Value.Dongle;
                foreach (string id in before) if (!usb.ContainsKey(id)) Store.Devices[id].DrainOnCable = false; // seen leaving the cable, so it did not charge on until the session
                before = usb.Keys.ToList();
                foreach (string id in Store.Devices.Keys)
                {
                    Status old; Status.TryGetValue(id, out old);
                    if (live.ContainsKey(id)) Set(id, live[id], now, usb);
                    else if (usb.ContainsKey(id)) Status[id] = old != null && old.Charging && !old.Estimated ? old : new Status { Busy = true };
                    else Status[id] = Guess(id, usb, now);
                }
            }
            progress();
            Parallel.ForEach(usb.Keys.Where(id => !live.ContainsKey(id)), new ParallelOptions { MaxDegreeOfParallelism = 8 }, id =>
            {
                Reading r = Source.Usb(id);
                lock (Gate) { if (r != null) Set(id, r, DateTime.Now, usb); else Status[id] = new Status(); }
                progress();
            });
            lock (Gate)
            {
                List<int?> levels = usb.Keys.Where(id => IsTracker(Store.Devices[id])).Select(id => Status[id].Level).ToList();
                if (Source.Blocked && usb.Keys.Any(id => !live.ContainsKey(id))) Doing = "SteamVR's USB tool can't be started.";
                if (levels.All(l => l.HasValue)) OnUsb = levels.Select(l => l.Value).ToList(); // one that did not answer may not be charged yet
            }
        }

        public static string Say(bool running, int live, int usb)
        {
            if (live > 0) return usb > 0 ? "Reading through SteamVR and USB." : "Reading through SteamVR.";
            return (usb > 0 ? "Reading over USB. " : "Nothing connected. ") + (running ? "SteamVR is open." : "SteamVR is closed.");
        }

        // The newest session of all devices together, or null.
        public Session Last()
        {
            Session last = Sessions.Values.OrderBy(s => s.End).LastOrDefault();
            return last == null ? null : new Session { Start = Sessions.Values.Where(s => s.End >= last.Start).Min(s => s.Start), End = last.End, Open = Sessions.Values.Any(s => s.Open) };
        }

        public static bool IsTracker(Saved s) { return s.Model == null || !s.Model.Contains("ontroller"); }

        void Set(string id, Reading r, DateTime now, Dictionary<string, DateTime?> usb)
        {
            Saved s = Store.Devices[id]; DateTime? plugged; usb.TryGetValue(id, out plugged); Session log; Sessions.TryGetValue(id, out log);
            Own.Learn(s, r, now, plugged, log);
            Status[id] = new Status { Level = r.Level, Charging = r.Charging };
            s.Level = r.Level; s.LevelAt = Own.Text(now); s.OnCable = r.Charging; s.Firmware = r.Firmware ?? s.Firmware;
        }

        Status Guess(string id, Dictionary<string, DateTime?> usb, DateTime now)
        {
            Saved s = Store.Devices[id]; Session last;
            if (IsTracker(s) || usb.Count == 0 || !Sessions.TryGetValue(id, out last) || last.Open) return new Status();
            DateTime? levelAt = Own.Time(s.LevelAt);
            return new Status { Charging = true, Estimated = true, Level = Calc.Estimate(last, s.Level, levelAt, usb.Values.Min() ?? now, now, Calc.Life(s, now), Calc.Take(s, now), Calc.Shut(s, now)) };
        }
    }
}
