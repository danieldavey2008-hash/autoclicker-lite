using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization.Json;

namespace AutoClickerLite
{
    public static class ConfigManager
    {
        private static readonly string _path = Path.Combine(
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),
            "config.json");

        private static readonly DataContractJsonSerializer _ser =
            new DataContractJsonSerializer(typeof(Config));

        public static Config Load()
        {
            if (!File.Exists(_path)) return new Config();
            try
            {
                using (var stream = File.OpenRead(_path))
                    return (Config)_ser.ReadObject(stream);
            }
            catch { return new Config(); }
        }

        public static void Save(Config config)
        {
            try
            {
                using (var stream = File.Create(_path))
                    _ser.WriteObject(stream, config);
            }
            catch { }
        }
    }
}
