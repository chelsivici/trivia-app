using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using Newtonsoft.Json;



namespace GUI
{
    public class Connect
    {
        private TcpClient client;

        private NetworkStream stream;

        public string roomID;

        public string username;


        public bool IsLogged;
        public bool IsConnected => client?.Connected ?? false;

        public Connect(string host = "127.0.0.1", int port = 49153)
        {
            try
            {
                client = new TcpClient();
                client.Connect(host, port);
                stream = client.GetStream();
            }
            catch (SocketException ex)
            {
                //handle connection failure
                System.Windows.MessageBox.Show($"failed to connect: {ex.Message}");
            }
        }

        public void buildMessage(int code, string json)
        {
            
            byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
            byte[] lengthBytes = BitConverter.GetBytes(jsonBytes.Length);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(lengthBytes);

            byte[] fullMsg = new byte[1 + 4 + jsonBytes.Length];
            fullMsg[0] = (byte)code; //opcode
            Array.Copy(lengthBytes, 0, fullMsg, 1, 4);
            Array.Copy(jsonBytes, 0, fullMsg, 5, jsonBytes.Length);


            this.Send(fullMsg);
        }
        public void Send(byte[] data)
        {
            if (IsConnected)
            {
                stream.Write(data, 0, data.Length);
            }
        }

        public string Receive()
        {
            if (!IsConnected) return null;

            byte[] header = ReadExact(9);
            byte status = header[0];

            int jsonLength =
                (int)header[1] +
                (int)header[2] +
                (int)header[3] +
                (int)header[4] +
                (int)header[5] +
                (int)header[6] +
                (int)header[7] +
                (int)header[8];

            if (jsonLength <= 0 || jsonLength > 127*8)
                throw new Exception("Invalid JSON length: " + jsonLength);

            byte[] jsonBuffer = ReadExact(jsonLength);
            return Encoding.UTF8.GetString(jsonBuffer);

           
        }





        public string RawReceive()
        {
            byte[] buffer = new byte[10000];
            int bytesRead = stream.Read(buffer, 0, buffer.Length);
            return Encoding.UTF8.GetString(buffer, 0, bytesRead);
        }







        private byte[] ReadExact(int length)
        {
            byte[] buffer = new byte[length];
            int totalRead = 0;

            while (totalRead < length)
            {
                int read = stream.Read(buffer, totalRead, length - totalRead);
                if (read == 0) throw new Exception("Connection closed during read.");
                totalRead += read;
            }

            return buffer;
        }




        public string GetFieldValue(string msg, string field)
        {
            try
            {
                var json = JsonConvert.DeserializeObject<Dictionary<string, object>>(msg);
                return json.ContainsKey(field) ? json[field]?.ToString() : null;
            }
            catch
            {
                return null;
            }
        }




        public void Close()
        {
            stream?.Close();
            client?.Close();
        }

        ~Connect()
        {
            Close();
        }




    public void SendJson(byte code, object obj)
    {
        string json = JsonConvert.SerializeObject(obj);
        byte[] jsonBytes = Encoding.UTF8.GetBytes(json);

        byte[] msg = new byte[1 + 4 + jsonBytes.Length];
        msg[0] = code;
        msg[1] = (byte)(jsonBytes.Length & 0xFF);
        msg[2] = (byte)((jsonBytes.Length >> 8) & 0xFF);
        msg[3] = (byte)((jsonBytes.Length >> 16) & 0xFF);
        msg[4] = (byte)((jsonBytes.Length >> 24) & 0xFF);


            Array.Copy(jsonBytes, 0, msg, 5, jsonBytes.Length);
        Send(msg);
    }
    



    }
}

