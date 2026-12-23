using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Collection definition that serializes every test touching process-wide WinForms STA state
/// (<see cref="System.Windows.Forms.Application.SetUnhandledExceptionMode"/> and the static
/// <see cref="System.Windows.Forms.Application.ThreadException"/> event).
/// </summary>
[CollectionDefinition("WinFormsSta", DisableParallelization = true)]
public class WinFormsStaCollection
{
}
