using UnityEngine;
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Generic;

namespace ChaosFlight
{
    public static class LanDiscovery
    {
        private const int Port = 47777;
        private const string Signature = "CHAOSFLIGHT";
        
        private static UdpClient _udp;
        private static Thread _thread;
        private static bool _running;
        
        private static readonly Dictionary<string, DateTime> _roomDict = new Dictionary<string, DateTime>();
        private static readonly object _lock = new object();

        public static List<string> Rooms
        {
            get
            {
                lock (_lock)
                {
                    var list = new List<string>();
                    var now = DateTime.Now;
                    var toRemove = new List<string>();
                    foreach (var kv in _roomDict)
                    {
                        if ((now - kv.Value).TotalSeconds < 5.0) list.Add(kv.Key);
                        else toRemove.Add(kv.Key);
                    }
                    foreach (var r in toRemove) _roomDict.Remove(r);
                    return list;
                }
            }
        }

        public static void StartHostAnnounce()
        {
            Stop();
            _running = true;
            _thread = new Thread(HostLoop);
            _thread.IsBackground = true;
            _thread.Start();
        }

        public static void StartListen()
        {
            Stop();
            _running = true;
            _udp = new UdpClient();
            _udp.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
            _thread = new Thread(ListenLoop);
            _thread.IsBackground = true;
            _thread.Start();
        }

        public static void Stop()
        {
            _running = false;
            if (_udp != null) { _udp.Close(); _udp = null; }
            if (_thread != null) { _thread.Join(500); _thread = null; }
            lock (_lock) { _roomDict.Clear(); }
        }

        private static void HostLoop()
        {
            using (var udp = new UdpClient())
            {
                udp.EnableBroadcast = true;
                var endpoint = new IPEndPoint(IPAddress.Broadcast, Port);
                string msg = $"{Signature}|{GetLocalIP()}|7777|Host";
                byte[] data = Encoding.UTF8.GetBytes(msg);
                while (_running)
                {
                    try { udp.Send(data, data.Length, endpoint); } catch { }
                    Thread.Sleep(1000);
                }
            }
        }

        private static void ListenLoop()
        {
            var endpoint = new IPEndPoint(IPAddress.Any, Port);
            while (_running && _udp != null)
            {
                try
                {
                    byte[] data = _udp.Receive(ref endpoint);
                    string msg = Encoding.UTF8.GetString(data);
                    if (msg.StartsWith(Signature))
                    {
                        var parts = msg.Split('|');
                        if (parts.Length >= 2)
                        {
                            string ip = parts[1];
                            lock (_lock) { _roomDict[ip] = DateTime.Now; }
                        }
                    }
                }
                catch { }
            }
        }

        public static string GetLocalIP()
        {
            try
            {
                foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork) return ip.ToString();
                }
            }
            catch { }
            return "127.0.0.1";
        }
    }
}
