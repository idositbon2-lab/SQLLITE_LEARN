using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace ViewModels
{
    public class WelcomeViewModel : BaseViewModel
    {
        public ICommand NavigateToLoginCommand { get; }
    
        public ICommand NavigateToRegisterCommand { get; }
        public WelcomeViewModel()
        {
            NavigateToRegisterCommand = new Command(async () => await OnNavigateToRegisterAsync());
            NavigateToLoginCommand = new Command(async () => await OnNavigateToLoginAsync());
        }

        private async Task OnNavigateToRegisterAsync()
        {
            await Shell.Current.GoToAsync("RegisterPage");
        }
        private async Task OnNavigateToLoginAsync()
        {
            await Shell.Current.GoToAsync("LoginPage");
        }
    }
}
