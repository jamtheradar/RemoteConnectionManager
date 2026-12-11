using System.ComponentModel;
using System.Windows;
using RemoteConnectionManager.App.ViewModels;

namespace RemoteConnectionManager.App.Views;

/// <summary>
/// Entry and folder editor. It fits its content until the user resizes it; after that the form
/// scrolls, and the size they chose is used again the next time it opens (until RCM closes).
/// </summary>
public partial class EntryEditorWindow : Window
{
    /// <summary>The size the user last dragged the editor to, for this run of the app.</summary>
    private static System.Windows.Size? _userSize;

    public EntryEditorWindow()
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height * 0.92;
        if (_userSize is { } size)
        {
            SizeToContent = SizeToContent.Manual;
            Width = size.Width;
            Height = Math.Min(size.Height, MaxHeight);
        }
        Loaded += (_, _) => { NameBox.Focus(); NameBox.SelectAll(); };
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // WPF turns SizeToContent off when the user drags an edge, so Manual means they chose this size.
        if (SizeToContent == SizeToContent.Manual) _userSize = new System.Windows.Size(ActualWidth, ActualHeight);
        base.OnClosing(e);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is EntryEditorViewModel vm && !vm.Validate()) return;
        DialogResult = true;
    }
}
