using System;
using System.Windows.Input;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    /// <summary>
    /// RelayCommand — ICommand wrapper dùng chung
    /// Hỗ trợ cả Action có param và không param
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        public RelayCommand(Action<object> execute, Func<object, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }
        // Overload không cần parameter
        public RelayCommand(Action execute, Func<bool> canExecute = null)
            : this(
                _ => execute(),
                canExecute == null ? (Func<object, bool>)null : _ => canExecute())
        {
        }

        public bool CanExecute(object parameter)
            => _canExecute == null || _canExecute(parameter);

        public void Execute(object parameter) => _execute(parameter);

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public void Invalidate() => CommandManager.InvalidateRequerySuggested();
    }
}