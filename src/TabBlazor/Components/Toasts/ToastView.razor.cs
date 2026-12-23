using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TabBlazor.Services;

namespace TabBlazor.Components.Toasts
{
    /// <summary>Renders a single toast notification, with optional auto-close countdown. Managed by <c>ToastService</c>.</summary>
    public partial class ToastView : IDisposable
    {
        [Inject] ToastService ToastService { get;set;}
        /// <summary>The toast model to render.</summary>
        [Parameter] public ToastModel Toast { get; set; }

        private CountdownTimer _countdownTimer;
        private int _progress => 100 - Toast.PercentComplete;

        protected override void OnInitialized()
        {
            if (Toast.Options.AutoClose)
            {
                _countdownTimer = new CountdownTimer(Toast.Options.Delay * 1000, Toast.PercentComplete);
                _countdownTimer.OnTick += CalculateProgress;
                _countdownTimer.Start();
            } 
        }

        private async void CalculateProgress(int percentComplete)
        {
            Toast.PercentComplete = percentComplete;
            if (percentComplete >= 100)
            {
                await Close();
            }
            await InvokeAsync(StateHasChanged);
        }

        public async Task Close()
        {
            await ToastService.RemoveToastAsync(Toast);
        }

        public void Dispose()
        {
            _countdownTimer?.Dispose();
            _countdownTimer = null;
        }
    }

}

