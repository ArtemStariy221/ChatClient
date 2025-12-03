using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace ChatClient
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private ObservableCollection<ChatMessage> _messages = new ObservableCollection<ChatMessage>();
        private ObservableCollection<ChatMessage> _allMessages = new ObservableCollection<ChatMessage>();
        private string _status = "Готов к отправке";
        private string _historyInfo = "История не загружена"; // Поле
        private Random _random = new Random();
        private bool _isSending = false;
        private const string HISTORY_FILE = "chat_history.json";
        private const string BACKUP_FILE = "chat_backup.json";

        // Свойства с INotifyPropertyChanged
        public ObservableCollection<ChatMessage> Messages
        {
            get => _messages;
            set
            {
                _messages = value;
                OnPropertyChanged();
            }
        }

        public string Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
            }
        }

        public string HistoryInfo
        {
            get => _historyInfo;
            set
            {
                _historyInfo = value;
                OnPropertyChanged();
            }
        }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            // Загрузка истории при запуске
            Loaded += async (s, e) => await LoadHistoryAsync();

            // Обработчик клавиш
            MessageTextBox.KeyDown += MessageTextBox_KeyDown;

            // Инициализация фильтров
            InitializeFilter();
        }

        private void InitializeFilter()
        {
            Messages = new ObservableCollection<ChatMessage>(_allMessages);
        }

        private async Task SendMessageAsync()
        {
            string text = MessageTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(text) || _isSending)
                return;

            _isSending = true;
            Status = "Отправка...";
            SendButton.IsEnabled = false;

            try
            {
                AddUserMessage(text);
                MessageTextBox.Clear();

                await SaveHistoryAsync();

                await Task.Delay(500 + _random.Next(1000));

                string[] responses = {
                    "Привет! Как дела?",
                    "Я получил ваше сообщение",
                    "Интересный вопрос, дайте подумать...",
                    "Сервер обрабатывает запрос",
                    "Всё работает отлично!",
                    "Есть какие-то ещё вопросы?",
                    "Понял вас, продолжайте",
                    "Это имитация ответа сервера",
                    "Обработка завершена успешно",
                    "Случайный ответ сервера"
                };

                AddServerMessage(responses[_random.Next(responses.Length)]);
                Status = "Сообщение отправлено";

                await SaveHistoryAsync();
            }
            catch (Exception ex)
            {
                Status = $"Ошибка: {ex.Message}";
                AddErrorMessage($"Ошибка сервера: {ex.Message}");
            }
            finally
            {
                _isSending = false;
                SendButton.IsEnabled = true;
                await Task.Delay(2000);
                Status = "Готов к отправке";

                ScrollToBottom();
                UpdateHistoryInfo();
            }
        }

        private void AddUserMessage(string text)
        {
            var message = new ChatMessage
            {
                Text = text,
                Sender = "Вы",
                Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                Date = DateTime.Now,
                TextColor = Brushes.Blue,
                StyleKey = "UserMessageStyle"
            };

            _allMessages.Add(message);
            Messages.Add(message);
        }

        private void AddServerMessage(string text)
        {
            var message = new ChatMessage
            {
                Text = text,
                Sender = "Сервер",
                Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                Date = DateTime.Now,
                TextColor = Brushes.Green,
                StyleKey = "ServerMessageStyle"
            };

            _allMessages.Add(message);
            Messages.Add(message);
        }

        private void AddErrorMessage(string text)
        {
            var message = new ChatMessage
            {
                Text = text,
                Sender = "Сервер (Ошибка)",
                Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                Date = DateTime.Now,
                TextColor = Brushes.Red,
                StyleKey = "ServerMessageStyle"
            };

            _allMessages.Add(message);
            Messages.Add(message);
        }

        private async Task SaveHistoryAsync()
        {
            try
            {
                var historyData = _allMessages.Select(m => new SerializableMessageData
                {
                    Text = m.Text,
                    Sender = m.Sender,
                    Timestamp = m.Timestamp,
                    Date = m.Date,
                    IsUserMessage = m.Sender == "Вы"
                }).ToList();

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                string json = JsonSerializer.Serialize(historyData, options);
                await File.WriteAllTextAsync(HISTORY_FILE, json, Encoding.UTF8);

                await File.WriteAllTextAsync(BACKUP_FILE, json, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сохранения: {ex.Message}");
            }
        }

        private async Task LoadHistoryAsync()
        {
            try
            {
                if (File.Exists(HISTORY_FILE))
                {
                    string json = await File.ReadAllTextAsync(HISTORY_FILE, Encoding.UTF8);
                    var historyData = JsonSerializer.Deserialize<SerializableMessageData[]>(json);

                    if (historyData != null && historyData.Length > 0)
                    {
                        _allMessages.Clear();
                        Messages.Clear();

                        foreach (var data in historyData)
                        {
                            var message = new ChatMessage
                            {
                                Text = data.Text,
                                Sender = data.Sender,
                                Timestamp = data.Timestamp,
                                Date = data.Date,
                                TextColor = data.IsUserMessage ? Brushes.Blue :
                                          data.Sender.Contains("Ошибка") ? Brushes.Red : Brushes.Green,
                                StyleKey = data.IsUserMessage ? "UserMessageStyle" : "ServerMessageStyle"
                            };

                            _allMessages.Add(message);
                            Messages.Add(message);
                        }

                        HistoryInfo = $"Загружено {_allMessages.Count} сообщений";
                        Status = "История загружена";

                        ScrollToBottom();
                    }
                }
                else
                {
                    AddServerMessage("Сервер запущен. Готов к общению!");
                    HistoryInfo = "Новая история создана";
                }
            }
            catch (Exception ex)
            {
                HistoryInfo = $"Ошибка загрузки: {ex.Message}";
                AddServerMessage("Не удалось загрузить историю");
            }
        }

        private void SaveHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "JSON файлы (*.json)|*.json|Все файлы (*.*)|*.*",
                FileName = $"chat_history_{DateTime.Now:yyyyMMdd_HHmmss}.json",
                DefaultExt = ".json"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    var historyData = _allMessages.Select(m => new SerializableMessageData
                    {
                        Text = m.Text,
                        Sender = m.Sender,
                        Timestamp = m.Timestamp,
                        Date = m.Date,
                        IsUserMessage = m.Sender == "Вы"
                    }).ToList();

                    var options = new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    };

                    string json = JsonSerializer.Serialize(historyData, options);
                    File.WriteAllText(saveDialog.FileName, json, Encoding.UTF8);

                    Status = $"История сохранена: {Path.GetFileName(saveDialog.FileName)}";
                    MessageBox.Show($"История сохранена:\n{saveDialog.FileName}",
                                  "Сохранение", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка:\n{ex.Message}",
                                  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void LoadHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            var openDialog = new OpenFileDialog
            {
                Filter = "JSON файлы (*.json)|*.json|Все файлы (*.*)|*.*",
                InitialDirectory = Environment.CurrentDirectory
            };

            if (openDialog.ShowDialog() == true)
            {
                try
                {
                    string json = await File.ReadAllTextAsync(openDialog.FileName, Encoding.UTF8);
                    var historyData = JsonSerializer.Deserialize<SerializableMessageData[]>(json);

                    if (historyData != null)
                    {
                        _allMessages.Clear();
                        Messages.Clear();

                        foreach (var data in historyData)
                        {
                            var message = new ChatMessage
                            {
                                Text = data.Text,
                                Sender = data.Sender,
                                Timestamp = data.Timestamp,
                                Date = data.Date,
                                TextColor = data.IsUserMessage ? Brushes.Blue :
                                          data.Sender.Contains("Ошибка") ? Brushes.Red : Brushes.Green,
                                StyleKey = data.IsUserMessage ? "UserMessageStyle" : "ServerMessageStyle"
                            };

                            _allMessages.Add(message);
                            Messages.Add(message);
                        }

                        HistoryInfo = $"Загружено {_allMessages.Count} сообщений";
                        Status = "История загружена";

                        MessageBox.Show($"Загружено {_allMessages.Count} сообщений",
                                      "Загрузка", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка:\n{ex.Message}",
                                  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Очистить всю историю?",
                                       "Подтверждение",
                                       MessageBoxButton.YesNo,
                                       MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _allMessages.Clear();
                Messages.Clear();

                AddServerMessage("История очищена. Сервер готов к общению!");

                HistoryInfo = "История очищена";
                Status = "Готов к отправке";

                try
                {
                    if (File.Exists(HISTORY_FILE)) File.Delete(HISTORY_FILE);
                    if (File.Exists(BACKUP_FILE)) File.Delete(BACKUP_FILE);
                }
                catch { }
            }
        }

        private void ExportToTxtButton_Click(object sender, RoutedEventArgs e)
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
                FileName = $"chat_export_{DateTime.Now:yyyyMMdd_HHmmss}.txt",
                DefaultExt = ".txt"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("=== ИСТОРИЯ ЧАТА ===");
                    sb.AppendLine($"Дата: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
                    sb.AppendLine($"Сообщений: {_allMessages.Count}");
                    sb.AppendLine(new string('=', 50));
                    sb.AppendLine();

                    foreach (var message in _allMessages)
                    {
                        sb.AppendLine($"[{message.Date:dd.MM.yyyy} {message.Timestamp}] {message.Sender}:");
                        sb.AppendLine(message.Text);
                        sb.AppendLine(new string('-', 50));
                    }

                    File.WriteAllText(saveDialog.FileName, sb.ToString(), Encoding.UTF8);

                    Status = "Экспорт завершен";
                    MessageBox.Show($"Экспорт завершен:\n{saveDialog.FileName}",
                                  "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка:\n{ex.Message}",
                                  "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void SearchTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            string searchText = SearchTextBox.Text.ToLower();

            if (string.IsNullOrWhiteSpace(searchText))
            {
                Messages = new ObservableCollection<ChatMessage>(_allMessages);
                return;
            }

            var filtered = _allMessages.Where(m =>
                m.Text.ToLower().Contains(searchText) ||
                m.Sender.ToLower().Contains(searchText)
            ).ToList();

            Messages = new ObservableCollection<ChatMessage>(filtered);
        }

        private void FilterComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (FilterComboBox.SelectedItem is System.Windows.Controls.ComboBoxItem item)
            {
                switch (item.Content.ToString())
                {
                    case "Все сообщения":
                        Messages = new ObservableCollection<ChatMessage>(_allMessages);
                        break;
                    case "Только мои":
                        Messages = new ObservableCollection<ChatMessage>(
                            _allMessages.Where(m => m.Sender == "Вы"));
                        break;
                    case "Только сервера":
                        Messages = new ObservableCollection<ChatMessage>(
                            _allMessages.Where(m => m.Sender != "Вы"));
                        break;
                }
            }
        }

        private void FilterByDateButton_Click(object sender, RoutedEventArgs e)
        {
            var todayMessages = _allMessages
                .Where(m => m.Date.Date == DateTime.Today)
                .ToList();

            Messages = new ObservableCollection<ChatMessage>(todayMessages);
            HistoryInfo = $"Сегодня: {todayMessages.Count} сообщений";
        }

        private void UpdateHistoryInfo()
        {
            HistoryInfo = $"Сообщений: {_allMessages.Count}";
        }

        private void ScrollToBottom()
        {
            if (MessagesList.Items.Count > 0)
            {
                MessagesList.ScrollIntoView(MessagesList.Items[MessagesList.Items.Count - 1]);
            }
        }

        private void MessageTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers != ModifierKeys.Shift)
            {
                SendButton_Click(sender, e);
                e.Handled = true;
            }
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            await SendMessageAsync();
        }

        private async void Window_Closing(object sender, CancelEventArgs e)
        {
            await SaveHistoryAsync();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class ChatMessage
    {
        public string Text { get; set; }
        public string Sender { get; set; }
        public string Timestamp { get; set; }
        public DateTime Date { get; set; }
        public Brush TextColor { get; set; }
        public string StyleKey { get; set; }
    }

    public class SerializableMessageData
    {
        public string Text { get; set; }
        public string Sender { get; set; }
        public string Timestamp { get; set; }
        public DateTime Date { get; set; }
        public bool IsUserMessage { get; set; }
    }
}