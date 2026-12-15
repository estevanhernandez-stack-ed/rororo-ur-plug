using System.Windows.Input;

namespace Labs626.UrPlug.UI;

/// <summary>A command that runs a synchronous action.</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public void Execute(object? parameter)
    {
        if (!CanExecute(parameter)) return;
        try { _execute(); }
        catch { /* A command never throws out to the dispatcher; the owner shows its own text. */ }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>A command that runs an async action. It never throws: the owner catches and shows text.</summary>
public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExecute;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public void Execute(object? parameter) => _ = RunAsync();

    /// <summary>Runs the action and returns when it is done. Tests await this.</summary>
    public async Task RunAsync()
    {
        if (!CanExecute(null)) return;
        try { await _execute().ConfigureAwait(true); }
        catch { /* A command never throws out to the dispatcher; the owner shows its own text. */ }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
