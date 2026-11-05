using Models;
using Services;
using System.Windows.Input;


namespace ViewModels
{
    public class RegisterViewModel : BaseViewModel
    {
        private readonly IDatabaseService _databaseService;

        private string _username = string.Empty;
        private string _email = string.Empty;
        private string _password = string.Empty;
        private string _confirmPassword = string.Empty;

        public string Username
        {
            get => _username;
            set
            {
                if (_username != value)
                {
                    _username = value;
                    OnPropertyChanged();
                    // מעדכן את הכפתור לבדוק האם התנאים להקלקה השתנו
                    ((Command)RegisterCommand).ChangeCanExecute();
                }
            }
        }

        public string Email
        {
            get => _email;
            set
            {
                if (_email != value)
                {
                    _email = value;
                    OnPropertyChanged();
                    ((Command)RegisterCommand).ChangeCanExecute();
                }
            }
        }

        public string Password
        {
            get => _password;
            set
            {
                if (_password != value)
                {
                    _password = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsPasswordMatch)); // דוגמה להודעה ויזואלית בזמן אמת לחיווי לתלמיד
                    ((Command)RegisterCommand).ChangeCanExecute();
                }
            }
        }

        public string ConfirmPassword
        {
            get => _confirmPassword;
            set
            {
                if (_confirmPassword != value)
                {
                    _confirmPassword = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsPasswordMatch));
                    ((Command)RegisterCommand).ChangeCanExecute();
                }
            }
        }

        // Property עזר המשתמש ב-OnPropertyChanged(nameof(...)) בדומה ל-HasStats שלכם
        public bool IsPasswordMatch => !string.IsNullOrEmpty(Password) && Password == ConfirmPassword;

        public ICommand RegisterCommand { get; }

        public RegisterViewModel(IDatabaseService databaseService)
        {
            _databaseService = databaseService;

            Title = "הרשמה";

            // שימוש ב-CanExecuteValue כדי לחסום את הלחיצה על הכפתור כל עוד השדות ריקים
            RegisterCommand = new Command(
                execute: async () => await RegisterAsync(),
                canExecute: () => CanRegister());
        }

        private bool CanRegister()
        {
            // הכפתור יהיה פעיל (Enabled) רק אם כל השדות מלאים והסיסמאות תואמות
            return !string.IsNullOrWhiteSpace(Username) &&
                   !string.IsNullOrWhiteSpace(Email) &&
                   !string.IsNullOrWhiteSpace(Password) &&
                   Password == ConfirmPassword;
        }
       
        private async Task RegisterAsync()
        {
            if (IsLoading) return;

            IsLoading = true;
            ((Command)RegisterCommand).ChangeCanExecute();

            var newUser = new User
            {
                Username = Username.Trim(),
                Email = Email.Trim(),
                Password = Password
            };

            bool isSuccess = await _databaseService.RegisterUserAsync(newUser);

            IsLoading = false;
            ((Command)RegisterCommand).ChangeCanExecute();

            if (isSuccess)
            {
                await ShowAlertAsync("הצלחה", "החשבון נוצר בהצלחה! כעת ניתן להתחבר", "אישור");
                //  לאחר ההרשמה ניווט ישיר ופשוט למסך הכניסה
                await Shell.Current.GoToAsync("LoginPage");
            }
            else
            {
                await ShowAlertAsync("שגיאה", "שם המשתמש כבר קיים במערכת", "אישור");
            }
        }

    }
}
