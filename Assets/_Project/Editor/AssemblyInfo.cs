using System.Runtime.CompilerServices;

// Macht die internen Editor-Tools (z. B. PixelCanvas) für die EditMode-Test-Assembly
// sichtbar, damit die deterministischen Mal-Helfer als Unit-Tests prüfbar sind.
[assembly: InternalsVisibleTo("Pitfall.Tests.EditMode")]
