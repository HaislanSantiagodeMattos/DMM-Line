using CommunityToolkit.Mvvm.ComponentModel;

namespace DMM_Line.ViewModels
{
    public abstract class ViewModelBase : ObservableObject
    {
        private readonly SynchronizationContext? _synchronizationContext = SynchronizationContext.Current;

        protected void DispatchToUi(Action action)
        {
            if (action is null)
            {
                return;
            }

            SynchronizationContext? synchronizationContext = _synchronizationContext;
            if (synchronizationContext is null || SynchronizationContext.Current == synchronizationContext)
            {
                action();
                return;
            }

            synchronizationContext.Post(static state => ((Action)state!).Invoke(), action);
        }
    }
}
