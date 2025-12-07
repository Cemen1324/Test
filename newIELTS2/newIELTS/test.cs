using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Windows.Forms;

namespace newIELTS
{
    public partial class test : Form
    {
        static string connectString = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=IELTS.mdb";
        private OleDbConnection myConnection;
        private int score; // Счетчик правильных ответов
        private DataTable questionAndAnswers; // Таблица для вопроса и его ответов
        private bool testFinished; // Булевое значение, которое показывает, завершен ли тест

        private int totalQuestions = 20; // Количество вопросов в тесте

        // Списки для отслеживания заданных вопросов и правильных ответов
        private List<int> askedQuestions = new List<int>();
        private List<string> correctAnswers = new List<string>();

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
        private int timeRemaining = 15 * 60; // Таймер
        public test()
        {
            InitializeComponent();
            myConnection = new OleDbConnection(connectString);
            myConnection.Open();
            LoadQuestionAndAnswers(); // Загрузка первого вопроса и ответов

            checkedListBoxAnswers.ItemCheck += new ItemCheckEventHandler(checkedListBoxAnswers_ItemCheck);
            buttonAnswer.Enabled = false;
            buttonFinishTest.Enabled = false;

            testFinished = false;

            // Установка начального значения таймера на метку
            int minutes = timeRemaining / 60;
            int seconds = timeRemaining % 60;
            labelTimer.Text = "Время: " + minutes.ToString("00") + ":" + seconds.ToString("00");

            // Настройка и запуск таймера
            timer1.Interval = 1000; // 1 секунда
            timer1.Tick += new EventHandler(timer1_Tick);
            timer1.Start();
        }
        // Обработчик события тика таймера
        private void timer1_Tick(object sender, EventArgs e)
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
                string message = "Время вышло! Вы ответили правильно на " + score + " из " + totalQuestions + " вопросов (" + correctAnswerPercentage.ToString("0.00") + "%).";
                MessageBox.Show(message, "Тестирование завершено", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Очистка данных и подготовка формы к закрытию
                score = 0;
                askedQuestions.Clear();
                correctAnswers.Clear();
                checkedListBoxAnswers.Items.Clear();
                labelQuestion.Text = "";
                buttonFinishTest.Enabled = true;
                buttonAnswer.Enabled = false;
                testFinished = true;
            }
        }
        private void checkedListBoxAnswers_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            int newCheckedItemsCount = checkedListBoxAnswers.CheckedItems.Count + (e.NewValue == CheckState.Checked ? 1 : -1); // Проверка количества выбранных ответов

            buttonAnswer.Enabled = newCheckedItemsCount > 0; // Активация кнопки ответа, если выбран хотя бы один ответ
        }
        private void test_Load(object sender, EventArgs e)
        {

        }
        private void LoadQuestionAndAnswers()
        {
            string query = "SELECT Questions.QuestionID, Questions.QuestionText, Answers.AnswerText, Answers.IsCorrectAnswer " +
                   "FROM Questions INNER JOIN Answers ON Questions.QuestionID = Answers.QuestionID"; // Запрос для получения вопросов и ответов из базы данных

            OleDbDataAdapter adapter = new OleDbDataAdapter(query, myConnection);
            DataTable allQuestionsAndAnswers = new DataTable();
            adapter.Fill(allQuestionsAndAnswers);

            // Получение уникальных идентификаторов вопросов
            var distinctQuestionIds = allQuestionsAndAnswers.AsEnumerable()
                .Select(row => row.Field<int>("QuestionID")).Distinct().ToList();

            // Выбор случайного вопроса, который еще не был задан
            Random random = new Random();
            int questionID;
            do
            {
                questionID = distinctQuestionIds[random.Next(distinctQuestionIds.Count)];
            }
            while (askedQuestions.Contains(questionID));
            askedQuestions.Add(questionID);

            // Фильтрация вопросов и ответов по выбранному вопросу
            questionAndAnswers = allQuestionsAndAnswers.AsEnumerable()
                .Where(row => row.Field<int>("QuestionID") == questionID).CopyToDataTable();

            if (questionAndAnswers.Rows.Count > 0)
            {
                labelQuestion.Text = "Вопрос " + askedQuestions.Count + " из " + totalQuestions + ": " + questionAndAnswers.Rows[0].Field<string>("QuestionText");
                for (int i = 0; i < questionAndAnswers.Rows.Count; i++)
                {
                    checkedListBoxAnswers.Items.Add(questionAndAnswers.Rows[i].Field<string>("AnswerText"));
                }
            }

            // Деактивация кнопки ответа после загрузки нового вопроса
            buttonAnswer.Enabled = false;
        }

        private void buttonAnswer_Click(object sender, EventArgs e)
        {
            // Подсчет правильных ответов
            int correctAnswersCount = 0;
            for (int i = 0; i < checkedListBoxAnswers.Items.Count; i++)
            {
                if (checkedListBoxAnswers.GetItemChecked(i) && questionAndAnswers.Rows.Count > 0 && questionAndAnswers.Rows[i].Field<bool>("IsCorrectAnswer"))
                {
                    correctAnswersCount++;
                    correctAnswers.Add(questionAndAnswers.Rows[i].Field<string>("AnswerText"));
                }
            }

            // Увеличение счетчика правильных ответов
            score += correctAnswersCount;

            // Проверка, все ли вопросы были заданы
            if (askedQuestions.Count == totalQuestions)
            {
                timer1.Stop();

                double correctAnswerPercentage = ((double)score / totalQuestions) * 100;
                string message = "Вы ответили правильно на " + score + " из " + totalQuestions + " вопросов (" + correctAnswerPercentage.ToString("0.00") + "%).";
                MessageBox.Show(message, "Тестирование завешено", MessageBoxButtons.OK, MessageBoxIcon.Information);

                score = 0;
                askedQuestions.Clear();
                correctAnswers.Clear();
                checkedListBoxAnswers.Items.Clear();
                labelQuestion.Text = "";
                buttonFinishTest.Enabled = true;

                buttonAnswer.Enabled = false;
                testFinished = true;
            }

            // Если тест еще не закончен, загрузка следующего вопроса
            else if (!testFinished)
            {
                checkedListBoxAnswers.Items.Clear();
                LoadQuestionAndAnswers();
                labelQuestion.Text = "Вопрос " + askedQuestions.Count + " из " + totalQuestions + ": " + questionAndAnswers.Rows[0].Field<string>("QuestionText");
            }
        }

        private void test_FormClosing(object sender, FormClosingEventArgs e)
        {
            myConnection.Close();
        }

        private void buttonFinishTest_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void groupBox2_Enter(object sender, EventArgs e)
        {

        }
    }
}
