using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Oxide.Core;
using Oxide.Core.Configuration;
using Oxide.Core.Extensions;
using Oxide.Core.Libraries.Covalence;
using Oxide.Core.Logging;
using Oxide.Core.Plugins;
using Answers = Oxide.Plugins.InternetData.Answers;
using PluginConfig = Oxide.Plugins.InternetData.PluginConfig;

internal static partial class Tests
{
    private sealed class Warnings : Logger
    {
        public readonly List<string> Lines = new List<string>();

        public Warnings() : base(true)
        {
        }

        public override void Write(LogType type, string format, params object[] args)
        {
            if (type == LogType.Warning)
            {
                Lines.Add(string.Format(format, args));
            }
        }
    }

    // The plugin's own LoadConfig on real files, with as much of Oxide around it as that needs.
    static partial void ConfigFile()
    {
        string dir = Path.Combine(Path.GetTempPath(), "umod-config-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        Server(dir, new CompoundLogger());
        string file = Path.Combine(dir, "InternetData.json");

        foreach (string text in new[]
        {
            "{\"ApiKey\":\"mine\",\"Cache minutes\":\"an hour\",\"Allowed addresses\":[\"203.0.113.7\"]}",
            "{\"ApiKey\":\"mine\",\"Allowed addresses\":[\"203.0.113.7\"]}",
            "{\"ApiKey\":\"mine\", oops",
        })
        {
            File.WriteAllText(file, text);
            PluginConfig read = Load(dir);
            Same("a config already there is left as it is", File.ReadAllText(file), text);
            bool whole = !text.Contains("oops");
            Same("its key is read when the file can be", read.ApiKey, whole ? "mine" : "");
            True("and its allowed list", read.Allows("203.0.113.7") == whole);
        }
        Directory.Delete(dir, true);
    }

    static partial void Settling()
    {
        var log = new Warnings();
        var logger = new CompoundLogger();
        logger.AddLogger(log);
        Server(Path.GetTempPath(), logger);
        var plugin = Plugin(Path.GetTempPath());
        var config = new PluginConfig { ApiKey = "mine" };
        config.KickOn["is_hosting"] = true;
        var answers = new Answers(10);
        Set(plugin, "config", config);
        Set(plugin, "answers", answers);
        Set(plugin, "saidMissing", new HashSet<string>());
        Set(plugin, "waiting", new Oxide.Plugins.InternetData.Waiting<IPlayer>(TimeSpan.FromSeconds(20)));
        MethodInfo settle = typeof(Oxide.Plugins.InternetData)
            .GetMethod("Settle", BindingFlags.Instance | BindingFlags.NonPublic);
        const string partial = "{\"is_vpn\":false,\"is_tor\":false}";

        settle.Invoke(plugin, new object[] { "203.0.113.7", 200, partial });
        settle.Invoke(plugin, new object[] { "203.0.113.8", 200, partial });
        True("a flag the key's answers lack is named once",
            log.Lines.Count == 1 && log.Lines[0].Contains("is_hosting"));
        True("and those answers are kept", answers.Count == 2);
        config.ApiKey = "";
        settle.Invoke(plugin, new object[] { "203.0.113.9", 200, partial });
        True("without a key too, since every such answer has the same fields", answers.Count == 3 && log.Lines.Count == 1);
    }

    // As much of Oxide as a plugin's config and log lines need.
    private static void Server(string dir, CompoundLogger logger)
    {
        var oxide = new OxideMod();
        Set(oxide, "InstanceDirectory", dir);
        Set(oxide, "RootLogger", logger);
        Set(oxide, "extensionManager", new ExtensionManager(new CompoundLogger()));
        Set(oxide, "Config", new OxideConfig(Path.Combine(dir, "oxide.config.json")));
        typeof(Interface).GetProperty("Oxide").SetValue(null, oxide);
    }

    private static Oxide.Plugins.InternetData Plugin(string dir)
    {
        // Its constructor wants a running game, which these tests don't.
        var plugin = (Oxide.Plugins.InternetData)RuntimeHelpers.GetUninitializedObject(typeof(Oxide.Plugins.InternetData));
        Set(plugin, "Name", "InternetData");
        Set(plugin, "Manager", new PluginManager(new CompoundLogger()) { ConfigPath = dir });
        return plugin;
    }

    private static PluginConfig Load(string dir)
    {
        Oxide.Plugins.InternetData plugin = Plugin(dir);
        typeof(Oxide.Plugins.InternetData).GetMethod("LoadConfig", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(plugin, null);
        return (PluginConfig)typeof(Oxide.Plugins.InternetData)
            .GetField("config", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(plugin);
    }

    private static void Set(object on, string name, object value)
    {
        for (Type type = on.GetType(); type != null; type = type.BaseType)
        {
            const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.DeclaredOnly;
            PropertyInfo property = type.GetProperty(name, Own);
            if (property != null && property.GetSetMethod(true) != null)
            {
                property.SetValue(on, value);
                return;
            }
            FieldInfo field = type.GetField(name, Own);
            if (field != null)
            {
                field.SetValue(on, value);
                return;
            }
        }
        throw new MissingMemberException(on.GetType().Name, name);
    }
}
