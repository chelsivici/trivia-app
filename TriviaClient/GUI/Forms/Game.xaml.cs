using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Threading;
using System.Data.SqlTypes;





namespace GUI.Forms
{
    public partial class Game : Page
    {
        private Connect _server;
        private DispatcherTimer timer;
        private int timeLeft;
        private int questionIndex = 0;
        private int correctAnswers = 0;
        private int totalQuestions = 10;
        private int questionTime;

        private CancellationTokenSource timerCancellation;


        private int currentCorrectAnswerId = 1;

        public Game(Connect server, uint time, uint questions, uint players, bool isAdmin)
        {
            InitializeComponent();
            _server = server;
            totalQuestions = (int)questions;
            questionTime = (int)time;
            StartNextQuestion();
        }

        private void StartNextQuestion()
        {
            if (questionIndex >= totalQuestions)
            {
                endGame();
                return;
                
            }

            _server.SendJson(68, new { });
            string responseStr = _server.Receive(); //no header 

            var response = JObject.Parse(responseStr);

            //if ((int)response["status"] != 30)
            //{
            //    MessageBox.Show("Failed to get question.");
            //    return;
            //}

            string questionText = (string)response["question"];
            var answers = (JObject)response["answers"];

            QuestionText.Text = questionText;
            AnswerBtn1.Content = answers["1"]?.ToString();
            AnswerBtn1.Tag = "1";
            AnswerBtn2.Content = answers["2"]?.ToString();
            AnswerBtn2.Tag = "2";
            AnswerBtn3.Content = answers["3"]?.ToString();
            AnswerBtn3.Tag = "3";
            AnswerBtn4.Content = answers["4"]?.ToString();
            AnswerBtn4.Tag = "4";

            timer?.Stop();
            StartTimer();
            UpdateStats();
        }

        private void StartTimer()
        {
            timerCancellation?.Cancel(); // Cancel previous timer
            timerCancellation = new CancellationTokenSource();
            var token = timerCancellation.Token;

            timeLeft = questionTime;
            TimerText.Text = $"{timeLeft}";

            Task.Run(async () =>
            {
                try
                {
                    while (timeLeft > 0)
                    {
                        await Task.Delay(1000, token);
                        timeLeft--;

                        Dispatcher.Invoke(() =>
                        {
                            TimerText.Text = $"{timeLeft}";
                        });
                    }

                    if (!token.IsCancellationRequested)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            SubmitAnswer(1); // Auto-pick first answer
                        });
                    }
                }
                catch (TaskCanceledException)
                {
                    // Timer was canceled, do nothing
                }
            }, token);
        }


        private void SubmitAnswer(int selectedId)
        {
            var answerObj = new 
                {
                    ansID = selectedId
                };

            timerCancellation?.Cancel(); // Stop timer thread

            int code = (int)ClientCodes.SUBMIT_ANS_REQUEST;
            string json = JsonConvert.SerializeObject(answerObj);

            _server.buildMessage(code, json);

            string responseStr = _server.Receive();
            var response = JObject.Parse(responseStr);

            if ((int)response["code"] == 31)
            {
                int correctId = (int)response["correctAnsID"];
                if (selectedId == correctId)
                    correctAnswers++;
            }

            questionIndex++;
            StartNextQuestion();
        }


        private void UpdateStats()
        {
            statsText.Text = $"correct: {correctAnswers} / {questionIndex + 1} of {totalQuestions}";
        }

        private void AnswerBtn_Click(object sender, RoutedEventArgs e)
        {
            //timer.Stop();
            int selectedId = int.Parse((string)((Button)sender).Tag);
            SubmitAnswer(selectedId);
        }

        private void ExitBtn_Click(object sender, RoutedEventArgs e)
        {
            timer.Stop();
            _server.SendJson(67, new { });
            _server.Receive();
            NavigationService.GoBack();
        }


        private void endGame()
        {
            timerCancellation?.Cancel();
            NavigationService.Navigate(new gameSummery(_server));
        }



        

    }
}
