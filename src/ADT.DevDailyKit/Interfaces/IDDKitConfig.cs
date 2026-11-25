using System;
using System.Collections.Generic;

namespace DDKit;

/// <summary>Contract implemented by source-generated appsettings root classes in consumer assemblies.</summary>
public interface IDDKitAppSettingsSection
{
    /// <summary>Hydrates generated properties from a configuration key lookup.</summary>
    void ApplyValues(Func<string, string?> lookup);

    /// <summary>Collects current property values keyed by colon-delimited configuration path.</summary>
    void CollectValues(IDictionary<string, object?> target);
}

/// <summary>Contract implemented by source-generated .env root classes in consumer assemblies.</summary>
public interface IDDKitEnvSection
{
    /// <summary>Maps C# property names to .env variable names.</summary>
    IReadOnlyDictionary<string, string> GetKeyMap();

    /// <summary>Hydrates generated properties from environment key/value pairs.</summary>
    void ApplyValues(IReadOnlyDictionary<string, string?> values);

    /// <summary>Collects current property values keyed by .env variable name.</summary>
    void CollectValues(IDictionary<string, string?> target);
}