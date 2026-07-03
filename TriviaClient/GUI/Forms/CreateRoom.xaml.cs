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

namespace GUI.Forms
{
    /// <summary>
    /// Interaction logic for CreateRoom.xaml
    /// </summary>
    public partial class CreateRoom : Page
    {
        private Connect _server;

        public CreateRoom(Connect server)
        {
            InitializeComponent();
            _server = server;
        }

        private void CreateRoomBtn_Click(object sender, RoutedEventArgs e)
        {
            error.Content = "";

            string roomName = RoomNameBox.Text;

            uint maxPlayers = (uint)MaxPlayersSlider.Value;
            uint numQuestions = (uint)QuestionCountSlider.Value;
            uint timePerQuestion = (uint)TimePerQSlider.Value;

            if (string.IsNullOrWhiteSpace(roomName))
            {
                MessageBox.Show("please enter a room name.");
                return;
            }

            var request = new
            {
                name = roomName,
                username = _server.username,
                maxPlayers = maxPlayers,
                numOfQuestions = numQuestions,
                timePerQuestion = timePerQuestion
            };

            int code = (int)ClientCodes.CREATE_ROOM_REQUEST;

            string json = JsonConvert.SerializeObject(request);

            _server.buildMessage(code, json);

            string response = _server.Receive();
            JObject jsonResp = JObject.Parse(response);

            int code1 = 0;

            if (jsonResp.ContainsKey("code"))
            {
                code1 = (int)jsonResp["code"];
            }
            else
            {
                error.Content = (string)jsonResp["msg"]; 
            }


            if (code1 == 21)
            {
                MessageBox.Show("room created successfully.");
                NavigationService.Navigate(new Room(_server, true));
            }
            else
            {
                MessageBox.Show("failed to create room.");
            }



        }


        private void GoBackBtn_Click(object sender, RoutedEventArgs e)
        {
            MainWindow mainWindow = (MainWindow)Application.Current.MainWindow;
            mainWindow.MainFrame.Content = null;
            mainWindow.mainGrid.Visibility = Visibility.Visible;
        }


    }
}
