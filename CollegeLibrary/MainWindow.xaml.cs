using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace CollegeLibrary
{
    public partial class MainWindow : Window
    {
        private string connectionString = @"Data Source=DESKTOP-K28955M\SQLEXPRESS;Initial Catalog=MiniLibrary;Integrated Security=True";
        private List<Book> allBooks = new List<Book>();
        private List<Author> allAuthors = new List<Author>();
        private List<Loan> allLoans = new List<Loan>();

        public class Book
        {
            public int BookID { get; set; }
            public string Title { get; set; } = string.Empty;
            public int? Year { get; set; }
            public Author Author { get; set; } = new Author();
            public bool IsArchived { get; set; }
        }

        public class Author
        {
            public int AuthorID { get; set; }
            public string FullName { get; set; } = string.Empty;
            public int? BirthYear { get; set; }
        }

        public class Student
        {
            public int StudentID { get; set; }
            public string LastName { get; set; } = string.Empty;
            public string FirstName { get; set; } = string.Empty;
            public string GroupName { get; set; } = string.Empty;
            public string FullName => $"{LastName} {FirstName}";
        }

        public class Loan
        {
            public int LoanID { get; set; }
            public Book Book { get; set; } = new Book();
            public Student Student { get; set; } = new Student();
            public DateTime LoanDate { get; set; }
            public DateTime DueDate { get; set; }
            public DateTime? ReturnDate { get; set; }
            public string Status => ReturnDate.HasValue ? "Возвращена" : "Активна";
        }

        public MainWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private async void LoadData()
        {
            try
            {
                await LoadBooksAsync();
                await LoadAuthorsAsync();
                await LoadLoansAsync();
                UpdateStatus("Данные загружены");
            }
            catch (Exception ex)
            {
                LogError(ex);
                MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }

        private async Task LoadBooksAsync()
        {
            allBooks.Clear();
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(@"
                    SELECT b.BookID, b.Title, b.Year, b.IsArchived, 
                           a.AuthorID, a.FullName, a.BirthYear 
                    FROM Books b 
                    INNER JOIN Authors a ON b.AuthorID = a.AuthorID", connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        allBooks.Add(new Book
                        {
                            BookID = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Year = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                            IsArchived = reader.GetBoolean(3),
                            Author = new Author
                            {
                                AuthorID = reader.GetInt32(4),
                                FullName = reader.GetString(5),
                                BirthYear = reader.IsDBNull(6) ? null : reader.GetInt32(6)
                            }
                        });
                    }
                }
            }

            var authorFilterList = new List<Author>();
            authorFilterList.Add(new Author { FullName = "Все авторы" });
            authorFilterList.AddRange(allAuthors);

            AuthorFilterComboBox.ItemsSource = authorFilterList;
            AuthorFilterComboBox.SelectedIndex = 0;

            ApplyBookFilters();
        }

        private async Task LoadAuthorsAsync()
        {
            allAuthors.Clear();
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand("SELECT AuthorID, FullName, BirthYear FROM Authors", connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        allAuthors.Add(new Author
                        {
                            AuthorID = reader.GetInt32(0),
                            FullName = reader.GetString(1),
                            BirthYear = reader.IsDBNull(2) ? null : reader.GetInt32(2)
                        });
                    }
                }
            }
            AuthorsGrid.ItemsSource = allAuthors;
        }

        private async Task LoadLoansAsync()
        {
            allLoans.Clear();
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                var command = new SqlCommand(@"
                    SELECT l.LoanID, l.LoanDate, l.DueDate, l.ReturnDate,
                           b.BookID, b.Title, b.IsArchived,
                           a.AuthorID, a.FullName AS AuthorName,
                           s.StudentID, s.LastName, s.FirstName, s.GroupName
                    FROM Loans l
                    INNER JOIN Books b ON l.BookID = b.BookID
                    INNER JOIN Authors a ON b.AuthorID = a.AuthorID
                    INNER JOIN Students s ON l.StudentID = s.StudentID", connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        allLoans.Add(new Loan
                        {
                            LoanID = reader.GetInt32(0),
                            LoanDate = reader.GetDateTime(1),
                            DueDate = reader.GetDateTime(2),
                            ReturnDate = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                            Book = new Book
                            {
                                BookID = reader.GetInt32(4),
                                Title = reader.GetString(5),
                                IsArchived = reader.GetBoolean(6),
                                Author = new Author
                                {
                                    AuthorID = reader.GetInt32(7),
                                    FullName = reader.GetString(8)
                                }
                            },
                            Student = new Student
                            {
                                StudentID = reader.GetInt32(9),
                                LastName = reader.GetString(10),
                                FirstName = reader.GetString(11),
                                GroupName = reader.GetString(12)
                            }
                        });
                    }
                }
            }
            LoansGrid.ItemsSource = allLoans;
        }

        private void ApplyBookFilters()
        {
            var filteredBooks = allBooks.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                string searchText = SearchTextBox.Text.ToLower();
                filteredBooks = filteredBooks.Where(b =>
                    b.Title.ToLower().Contains(searchText) ||
                    b.Author.FullName.ToLower().Contains(searchText));
            }

            if (AuthorFilterComboBox.SelectedItem is Author selectedAuthor && selectedAuthor.FullName != "Все авторы")
            {
                filteredBooks = filteredBooks.Where(b => b.Author.AuthorID == selectedAuthor.AuthorID);
            }

            if (!ShowArchivedCheckBox.IsChecked == true)
            {
                filteredBooks = filteredBooks.Where(b => !b.IsArchived);
            }

            BooksGrid.ItemsSource = filteredBooks.ToList();
            UpdateStatus($"Книг: {filteredBooks.Count()}/{allBooks.Count}");
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyBookFilters();
        }

        private void AuthorFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyBookFilters();
        }

        private void ShowArchivedCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            ApplyBookFilters();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditWindow();
            editWindow.Owner = this;
            editWindow.ShowDialog();

            if (editWindow.IsSaved)
            {
                LoadData();
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (BooksTab.IsSelected && BooksGrid.SelectedItem is Book selectedBook)
            {
                MessageBox.Show($"Редактирование книги: {selectedBook.Title}");
                // Здесь должна быть логика редактирования книги
            }
            else if (AuthorsTab.IsSelected && AuthorsGrid.SelectedItem is Author selectedAuthor)
            {
                MessageBox.Show($"Редактирование автора: {selectedAuthor.FullName}");
                // Здесь должна быть логика редактирования автора
            }
            else if (LoansTab.IsSelected && LoansGrid.SelectedItem is Loan selectedLoan)
            {
                if (selectedLoan.ReturnDate.HasValue)
                {
                    MessageBox.Show("Нельзя редактировать возвращенную книгу");
                    return;
                }

                // Оформление возврата книги
                if (MessageBox.Show($"Оформить возврат книги '{selectedLoan.Book.Title}'?", "Возврат книги",
                    MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var connection = new SqlConnection(connectionString))
                        {
                            connection.Open();
                            var command = new SqlCommand(
                                "UPDATE Loans SET ReturnDate = @ReturnDate WHERE LoanID = @LoanID",
                                connection);
                            command.Parameters.AddWithValue("@ReturnDate", DateTime.Today);
                            command.Parameters.AddWithValue("@LoanID", selectedLoan.LoanID);
                            command.ExecuteNonQuery();
                        }
                        LoadData();
                        UpdateStatus("Книга успешно возвращена");
                    }
                    catch (Exception ex)
                    {
                        LogError(ex);
                        MessageBox.Show($"Ошибка при оформлении возврата: {ex.Message}");
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите запись для редактирования");
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (BooksTab.IsSelected && BooksGrid.SelectedItem is Book book)
            {
                DeleteBook(book);
            }
            else if (AuthorsTab.IsSelected && AuthorsGrid.SelectedItem is Author author)
            {
                DeleteAuthor(author);
            }
            else if (LoansTab.IsSelected && LoansGrid.SelectedItem is Loan loan)
            {
                DeleteLoan(loan);
            }
            else
            {
                MessageBox.Show("Выберите запись для удаления");
            }
        }

        private void DeleteBook(Book book)
        {
            if (MessageBox.Show($"Удалить книгу '{book.Title}'?", "Подтверждение",
                MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqlCommand("DELETE FROM Books WHERE BookID = @BookID", connection);
                        command.Parameters.AddWithValue("@BookID", book.BookID);
                        command.ExecuteNonQuery();
                    }
                    LoadData();
                    UpdateStatus("Книга удалена");
                }
                catch (Exception ex)
                {
                    LogError(ex);
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
        }

        private void DeleteAuthor(Author author)
        {
            if (MessageBox.Show($"Удалить автора '{author.FullName}'?", "Подтверждение",
                MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqlCommand("DELETE FROM Authors WHERE AuthorID = @AuthorID", connection);
                        command.Parameters.AddWithValue("@AuthorID", author.AuthorID);
                        command.ExecuteNonQuery();
                    }
                    LoadData();
                    UpdateStatus("Автор удален");
                }
                catch (SqlException ex) when (ex.Number == 547) // Ошибка внешнего ключа
                {
                    MessageBox.Show("Нельзя удалить автора, у которого есть книги");
                }
                catch (Exception ex)
                {
                    LogError(ex);
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
        }

        private void DeleteLoan(Loan loan)
        {
            if (MessageBox.Show($"Удалить запись о выдаче книги '{loan.Book.Title}' студенту {loan.Student.FullName}?", "Подтверждение",
                MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqlCommand("DELETE FROM Loans WHERE LoanID = @LoanID", connection);
                        command.Parameters.AddWithValue("@LoanID", loan.LoanID);
                        command.ExecuteNonQuery();
                    }
                    LoadData();
                    UpdateStatus("Запись о выдаче удалена");
                }
                catch (Exception ex)
                {
                    LogError(ex);
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void UpdateStatus(string message)
        {
            StatusTextBlock.Text = message;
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
                // Не показываем ошибку логирования пользователю
            }
        }
    }
}