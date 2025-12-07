using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace newIELTS
{
    public partial class readingTest : Form
    {
        static string connectString = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=IELTS.mdb";
        private OleDbConnection myConnection;
        private Stack<int> questionIds = new Stack<int>(); // Стек для идентификаторов вопросов
        private List<int> usedTextIds = new List<int>(); // Cписок для использованных идентификаторов текстов
        private int totalQuestions = 0;
        private int score = 0;
        private int currentTextId;
        private int currentQuestionId; // Переменная для хранения текущего ID вопроса

        private Timer timer;
        private int timeRemaining = 60 * 20; // 20 минут в секундах (60 * 20)

        // Код делающий кнопку крестик не активной
        private const int CS_NOCLOSE = 0x200;
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle = cp.ClassStyle | CS_NOCLOSE;
                return cp;
            }
        }
        public readingTest(int textId, bool useTimer)
        {
            InitializeComponent();
            // Установка начального значения таймера на метку
            int minutes = timeRemaining / 60;
            int seconds = timeRemaining % 60;
            labelTimer.Text = "Время: " + minutes.ToString("00") + ":" + seconds.ToString("00");

            if (useTimer)
            {
                timer = new Timer();
                timer.Interval = 1000; // 1 секунда
                timer.Tick += Timer_Tick;
                timer.Start();
            }
            else
            {
                labelTimer.Visible = false; // Скрывает метку таймера, если таймер не используется
            }
            try
            {
                myConnection = new OleDbConnection(connectString);
                myConnection.Open();
                LoadTextAndQuestions(textId); // Загрузка текста по переданному ID
            }
            catch (Exception ex)
            {
                MessageBox.Show("Произошла ошибка при работе с базой данных: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            buttonFinishTest.Enabled = false;  // Кнопка "Закончить тестирование" неактивна при старте
            buttonAnswer.Enabled = false;  // Кнопка "Ответить" неактивна при старте
            checkedListBoxAnswers.ItemCheck += checkedListBoxAnswers_ItemCheck; // Подписка на событие
        }
        private void Timer_Tick(object sender, EventArgs e)
        {
            timeRemaining--;

            // Обновление отображаемого времени на форме
            int minutes = timeRemaining / 60;
            int seconds = timeRemaining % 60;
            labelTimer.Text = "Время: " + minutes.ToString("00") + ":" + seconds.ToString("00");

            // Если время истекло, завершить тест
            if (timeRemaining <= 0)
            {
                Timer timer = sender as Timer;
                timer.Stop();

                // Расчет и показ результатов теста
                double correctAnswerPercentage = ((double)score / totalQuestions) * 100;
                string message = "Вы ответили правильно на " + score + " из " + totalQuestions + " вопросов (" + correctAnswerPercentage.ToString("0.00") + "%).";
                MessageBox.Show(message, "Тестирование завершено", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Очистка данных и подготовка формы к закрытию
                score = 0;
                totalQuestions = 0;
                richTextBoxText.Clear();
                labelQuestion.Text = "";
                checkedListBoxAnswers.Items.Clear();
                buttonFinishTest.Enabled = true;
                buttonAnswer.Enabled = false;
            }
        }
        private void reading_Load(object sender, EventArgs e)
        {


            // Загрузка случайного текста и вопросов при загрузке формы
            //LoadRandomTextAndQuestions();
        }

        private void LoadRandomTextAndQuestions()
        {
            // Очистка стека вопросов перед загрузкой нового текста и его вопросов
            // Получение идентификаторов всех текстов из базы данных и выбор случайного идентификатора
            // Загрузка выбранного текста и связанных с ним вопросов и ответов

            questionIds.Clear(); // очистка стека вопросов перед загрузкой нового текста и его вопросов
            try
            {
                // Получение ID всех текстов
                List<int> textIds = new List<int>();
                string query = "SELECT IDТекста FROM Тексты";
                OleDbCommand command = new OleDbCommand(query, myConnection);
                OleDbDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    // Если несколько текстов

                    //int id = Convert.ToInt32(reader["IDТекста"]);
                    //if (!usedTextIds.Contains(id))
                    //{
                    //    textIds.Add(id);
                    //}
                    int id = Convert.ToInt32(reader["IDТекста"]);
                    textIds.Add(id);
                }
                reader.Close();

                // Если нет ни одного текста, вызываем исключение
                if (textIds.Count == 0)
                {
                    throw new Exception("В базе данных нет доступных текстов");
                }

                Random random = new Random();

                // Если в списке только один текст, выбираем его, иначе генерируем случайное число
                if (textIds.Count > 1)
                {
                    currentTextId = textIds[random.Next(textIds.Count)];
                }
                else
                {
                    currentTextId = textIds[0];
                }

                usedTextIds.Add(currentTextId);

                // Загрузка выбранного текста и связанных с ним вопросов и ответов
                LoadTextAndQuestions(currentTextId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Произошла ошибка при работе с базой данных: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        private void LoadTextAndQuestions(int textId)
        {
            // Загрузка текста из базы данных по идентификатору
            // Загрузка вопросов и ответов по идентификатору текста
            // Загрузка следующего вопроса

            // Загрузка текста
            string query = $"SELECT * FROM Тексты WHERE IDТекста = {textId}";
            OleDbCommand command = new OleDbCommand(query, myConnection);
            OleDbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                richTextBoxText.Text = reader["Текст"].ToString();
            }
            reader.Close();

            // Загрузка вопросов и ответов
            query = $"SELECT * FROM Вопросы WHERE IDТекста = {textId} ORDER BY IDВопроса DESC"; // Добавлено сортировка по убыванию
            command = new OleDbCommand(query, myConnection);
            reader = command.ExecuteReader();
            while (reader.Read())
            {
                int questionId = Convert.ToInt32(reader["IDВопроса"]);
                questionIds.Push(questionId); // Загружаем ID вопроса в стек
            }
            reader.Close();

            LoadNextQuestion();
        }

        private void LoadNextQuestion()
        {
            // Если все вопросы по текущему тексту отвечены, вывод результата и очистка интерфейса
            // Если есть еще вопросы, загрузка следующего вопроса (не работает) 
            if (questionIds.Count > 0)
            {
                // Увеличиваем количество вопросов, если есть еще вопросы
                totalQuestions++;
            }

            if (questionIds.Count == 0)
            {
                // Останавливаем таймер перед выводом результатов
                if (timer != null)
                {
                    timer.Stop();
                }

                // Все вопросы по текущему тексту отвечены, выводим результаты
                double correctAnswerPercentage = (double)score / totalQuestions * 100;
                string message = "Вы ответили правильно на " + score + " из " + totalQuestions + " вопросов (" + correctAnswerPercentage.ToString("0.00") + "%).";
                MessageBox.Show(message, "Тестирование завешено", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Сбрасываем счетчики
                score = 0;
                totalQuestions = 0;

                // Очищаем интерфейс и делаем кнопку "Закончить тестирование" активной
                richTextBoxText.Clear();
                labelQuestion.Text = "";
                checkedListBoxAnswers.Items.Clear();
                buttonAnswer.Enabled = false;
                buttonFinishTest.Enabled = true;

                // Загружаем следующий текст и его вопросы
                //LoadRandomTextAndQuestions();

                return;
            }

            currentQuestionId = questionIds.Pop(); // Обновляем текущий ID вопроса

            // Загрузка вопроса
            string query = $"SELECT * FROM Вопросы WHERE IDВопроса = {currentQuestionId}";
            OleDbCommand command = new OleDbCommand(query, myConnection);
            OleDbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                labelQuestion.Text = reader["Вопрос"].ToString();
            }
            reader.Close();

            // Загрузка ответов
            checkedListBoxAnswers.Items.Clear();
            query = $"SELECT * FROM Ответы WHERE IDВопроса = {currentQuestionId}";
            command = new OleDbCommand(query, myConnection);
            reader = command.ExecuteReader();
            while (reader.Read())
            {
                checkedListBoxAnswers.Items.Add(reader["Ответ"].ToString());
            }
            reader.Close();
        }

        private void buttonAnswer_Click(object sender, EventArgs e)
        {
            // Отключение кнопки "Ответить" после ответа на вопрос
            // Проверка ответа пользователя и увеличение счета, если ответ верный
            // Загрузка следующего вопроса

            buttonAnswer.Enabled = false;  // Отключаем кнопку "Ответить" после ответа на вопрос

            // Проверка ответа пользователя
            for (int i = 0; i < checkedListBoxAnswers.Items.Count; i++)
            {
                if (checkedListBoxAnswers.GetItemChecked(i))
                {
                    string userAnswer = checkedListBoxAnswers.Items[i].ToString();
                    string query = $"SELECT * FROM Ответы WHERE IDВопроса = {currentQuestionId} AND Правильность = True";
                    OleDbCommand command = new OleDbCommand(query, myConnection);
                    OleDbDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        if (userAnswer == reader["Ответ"].ToString())
                        {
                            score++;
                            break;
                        }
                    }
                    reader.Close();
                }
            }

            LoadNextQuestion();
        }

        private void buttonFinishTest_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void checkedListBoxAnswers_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            // Проверка отмеченных ответов и активация кнопки "Ответить", если хотя бы один ответ отмечен

            int expectedCheckedItemsCount = checkedListBoxAnswers.CheckedItems.Count;

            // Если мы ставим отметку, увеличиваем ожидаемое количество
            if (e.NewValue == CheckState.Checked)
            {
                expectedCheckedItemsCount++;
            }
            // Если мы снимаем отметку, уменьшаем ожидаемое количество
            else if (e.NewValue == CheckState.Unchecked)
            {
                expectedCheckedItemsCount--;
            }
            // Если хотя бы один ответ ожидается быть отмеченным, активируем кнопку "Ответить"
            if (expectedCheckedItemsCount > 0)
            {
                buttonAnswer.Enabled = true;
            }
            else
            {
                buttonAnswer.Enabled = false;
            }
        }

        private void buttonInfo_Click(object sender, EventArgs e)
        {
            //Старое

            //string messageInfo = "В этом разделе вы найдете тексты для чтения, которые помогут вам подготовиться к разделу \"Чтение\" экзамена IELTS.\n\n" +
            //"Слева расположен текст для чтения. Постарайтесь понять основную идею текста и детали. " +
            //"Справа представлены вопросы, которые основаны на тексте. Ответьте на них, основываясь на вашем понимании текста.";

            
        }

        private void buttonTextSetting_Click(object sender, EventArgs e)
        {
            fontDialogRichTextBoxText.ShowDialog();
            richTextBoxText.Font = fontDialogRichTextBoxText.Font;
        }
    }
}