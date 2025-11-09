using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace REKO.Classes
{
    public class CarouselPageItem : INotifyPropertyChanged
    {
        private bool _canContinue = false;
        private Color _continueButtonColor = Colors.LightGray;
        private string _question;

        public string Question
        {
            get => _question;
            set
            {
                _question = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<QuizOption> Options { get; set; }

        public bool CanContinue
        {
            get => _canContinue;
            set
            {
                _canContinue = value;
                OnPropertyChanged();
            }
        }

        public Color ContinueButtonColor
        {
            get => _continueButtonColor;
            set
            {
                _continueButtonColor = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
