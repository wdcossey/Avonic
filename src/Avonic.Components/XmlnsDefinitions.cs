using Avalonia.Metadata;

// Avonic's one address in XAML, xmlns:av="https://github.com/wdcossey/Avonic", which Avonic.Themes shares (#459). An app's XAML
// depends on it: a namespace can be added here, never taken away. Gestures and Overlays aren't, as XAML has no use for them.
// Two types under it can't share a name, internal ones included: XamlAddressTests says why, and fails.
[assembly: XmlnsDefinition("https://github.com/wdcossey/Avonic", "Avonic.Components")]
[assembly: XmlnsDefinition("https://github.com/wdcossey/Avonic", "Avonic.Components.Animation")]
[assembly: XmlnsDefinition("https://github.com/wdcossey/Avonic", "Avonic.Components.Behaviors")]
[assembly: XmlnsDefinition("https://github.com/wdcossey/Avonic", "Avonic.Components.Controls")]
[assembly: XmlnsPrefix("https://github.com/wdcossey/Avonic", "av")]
