namespace MultiTenant.Demo.VulnerableExamples;

public sealed class VulnerableDemoOptions
{
    public const string SectionName = "VulnerableDemo";

    /// <summary>
    /// Must be explicitly set to true. Disabled by default.
    /// </summary>
    public bool Enabled { get; set; }
}
