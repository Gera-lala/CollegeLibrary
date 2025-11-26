using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace CollegeLibrary
{
    public partial class EditWindow : Window
    {
        private string connectionString = @"Data Source=DESKTOP-K28955M\SQLEXPRESS;Initial Catalog=MiniLibrary;Integrated Security=True";
        public bool IsSaved { get; private set; } = false;

        public EditWindow()
        {
            InitializeComponent();
            TypeComboBox.SelectionChanged += TypeComboBox_SelectionChanged;
            LoadAuthors();
            LoadStudents();
            ShowBookPanel();
        }

        private void TypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TypeComboBox.SelectedIndex == 0)
                ShowBookPanel();
            else if (TypeComboBox.SelectedIndex == 1)
                ShowAuthorPanel();
            else if (TypeComboBox.SelectedIndex == 2)
                ShowLoanPanel();
        }

        private void ShowBookPanel()
        {
            BookPanel.Visibility = Visibility.Visible;
            AuthorPanel.Visibility = Visibility.Collapsed;
            LoanPanel.Visibility = Visibility.Collapsed;
        }

        private void ShowAuthorPanel()
        {
            BookPanel.Visibility = Visibility.Collapsed;
            AuthorPanel.Visibility = Visibility.Visible;
            LoanPanel.Visibility = Visibility.Collapsed;
        }

        private void ShowLoanPanel()
        {
            BookPanel.Visibility = Visibility.Collapsed;
            AuthorPanel.Visibility = Visibility.Collapsed;
            LoanPanel.Visibility = Visibility.Visible;

            // Устанавливаем текущие даты по умолчанию
            LoanDatePicker.SelectedDate = DateTime.Today;
            DueDatePicker.SelectedDate = DateTime.Today.AddDays(14);
        }

        private void LoadAuthors()
        {
            try
            {
                var authors = new List<MainWindow.Author>();
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqlCommand("SELECT AuthorID, FullName FROM Authors", connection);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            authors.Add(new MainWindow.Author
                            {
                                AuthorID = reader.GetInt32(0),
                                FullName = reader.GetString(1)
                            });
                        }
                    }
                }
                AuthorComboBox.ItemsSource = authors;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки авторов: {ex.Message}");
                LogError(ex);
            }
        }

        private void LoadStudents()
        {
            try
            {
                var students = new List<MainWindow.Student>();
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqlCommand("SELECT StudentID, LastName, FirstName, GroupName FROM Students", connection);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            students.Add(new MainWindow.Student
                            {
                                StudentID = reader.GetInt32(0),
                                LastName = reader.GetString(1),
                                FirstName = reader.GetString(2),
                                GroupName = reader.GetString(3)
                            });
                        }
                    }
                }
                StudentComboBox.ItemsSource = students;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки студентов: {ex.Message}");
                LogError(ex);
            }
        }

        private void LoadBooks()
        {
            try
            {
                var books = new List<MainWindow.Book>();
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqlCommand(@"
                        SELECT b.BookID, b.Title, a.FullName 
                        FROM Books b
                        INNER JOIN Authors a ON b.AuthorID = a.AuthorID
                        WHERE b.IsArchived = 0", connection);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            books.Add(new MainWindow.Book
                            {
                                BookID = reader.GetInt32(0),
                                Title = reader.GetString(1),
                                Author = new MainWindow.Author { FullName = reader.GetString(2) }
                            });
                        }
                    }
                }
                BookComboBox.ItemsSource = books;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки книг: {ex.Message}");
                LogError(ex);
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (TypeComboBox.SelectedIndex == 0) // Книга
                {
                    if (string.IsNullOrWhiteSpace(BookTitleTextBox.Text))
                    {
                        MessageBox.Show("Введите название книги");
                        return;
                    }

                    if (AuthorComboBox.SelectedItem == null)
                    {
                        MessageBox.Show("Выберите автора");
                        return;
                    }

                    using (var connection = new SqlConnection(connectionString))
                    {
                        await connection.OpenAsync();
                        var command = new SqlCommand(
                            "INSERT INTO Books (Title, Year, AuthorID, IsArchived) VALUES (@Title, @Year, @AuthorID, @IsArchived)",
                            connection);

                        command.Parameters.AddWithValue("@Title", BookTitleTextBox.Text);
                        command.Parameters.AddWithValue("@Year", int.TryParse(YearTextBox.Text, out int year) ? year : (object)DBNull.Value);
                        command.Parameters.AddWithValue("@AuthorID", ((MainWindow.Author)AuthorComboBox.SelectedItem).AuthorID);
                        command.Parameters.AddWithValue("@IsArchived", IsArchivedCheckBox.IsChecked ?? false);

                        await command.ExecuteNonQueryAsync();
                    }

                    MessageBox.Show("Книга успешно добавлена!");
                    IsSaved = true;
                    Close();
                }
                else if (TypeComboBox.SelectedIndex == 1) // Автор
                {
                    if (string.IsNullOrWhiteSpace(AuthorNameTextBox.Text))
                    {
                        MessageBox.Show("Введите ФИО автора");
                        return;
                    }

                    using (var connection = new SqlConnection(connectionString))
                    {
                        await connection.OpenAsync();
                        var command = new SqlCommand(
                            "INSERT INTO Authors (FullName, BirthYear) VALUES (@FullName, @BirthYear)",
                            connection);

                        command.Parameters.AddWithValue("@FullName", AuthorNameTextBox.Text);
                        command.Parameters.AddWithValue("@BirthYear", int.TryParse(BirthYearTextBox.Text, out int birthYear) ? birthYear : (object)DBNull.Value);

                        await command.ExecuteNonQueryAsync();
                    }

                    MessageBox.Show("Автор успешно добавлен!");
                    IsSaved = true;
                    Close();
                }
                else if (TypeComboBox.SelectedIndex == 2) // Выдача
                {
                    if (BookComboBox.SelectedItem == null)
                    {
                        MessageBox.Show("Выберите книгу");
                        return;
                    }

                    if (StudentComboBox.SelectedItem == null)
                    {
                        MessageBox.Show("Выберите студента");
                        return;
                    }

                    if (!LoanDatePicker.SelectedDate.HasValue)
                    {
                        MessageBox.Show("Укажите дату выдачи");
                        return;
                    }

                    if (!DueDatePicker.SelectedDate.HasValue)
                    {
                        MessageBox.Show("Укажите срок возврата");
                        return;
                    }

                    DateTime loanDate = LoanDatePicker.SelectedDate.Value;
                    DateTime dueDate = DueDatePicker.SelectedDate.Value;

                    if (dueDate < loanDate)
                    {
                        MessageBox.Show("Дата возврата не может быть раньше даты выдачи");
                        return;
                    }

                    // Проверка на активную выдачу этой книги
                    if (!await IsBookAvailableAsync(((MainWindow.Book)BookComboBox.SelectedItem).BookID))
                    {
                        MessageBox.Show("Эта книга уже выдана и еще не возвращена");
                        return;
                    }

                    using (var connection = new SqlConnection(connectionString))
                    {
                        await connection.OpenAsync();
                        var command = new SqlCommand(
                            @"INSERT INTO Loans (BookID, StudentID, LoanDate, DueDate) 
                              VALUES (@BookID, @StudentID, @LoanDate, @DueDate)",
                            connection);

                        command.Parameters.AddWithValue("@BookID", ((MainWindow.Book)BookComboBox.SelectedItem).BookID);
                        command.Parameters.AddWithValue("@StudentID", ((MainWindow.Student)StudentComboBox.SelectedItem).StudentID);
                        command.Parameters.AddWithValue("@LoanDate", loanDate);
                        command.Parameters.AddWithValue("@DueDate", dueDate);

                        await command.ExecuteNonQueryAsync();
                    }

                    MessageBox.Show("Книга успешно выдана студенту!");
                    IsSaved = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                LogError(ex);
                MessageBox.Show($"Ошибка сохранения: {ex.Message}");
            }
        }

        private async Task<bool> IsBookAvailableAsync(int bookId)
        {
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    var command = new SqlCommand(
                        @"SELECT COUNT(*) FROM Loans 
                          WHERE BookID = @BookID AND ReturnDate IS NULL",
                        connection);
                    command.Parameters.AddWithValue("@BookID", bookId);
                    int activeLoans = (int)await command.ExecuteScalarAsync();
                    return activeLoans == 0;
                }
            }
            catch (Exception ex)
            {
                LogError(ex);
                return false;
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void LogError(Exception ex)
        {
            try
            {
                string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {ex.GetType().Name}: {ex.Message}{Environment.NewLine}{ex.StackTrace}{Environment.NewLine}";
                File.AppendAllText("app.log", logEntry);
            }
            catch
            {
              
            }
        }

        private void BookComboBox_DropDownOpened(object sender, EventArgs e)
        {
            LoadBooks();
        }

        private void StudentComboBox_DropDownOpened(object sender, EventArgs e)
        {
            LoadStudents();
        }
    }
}