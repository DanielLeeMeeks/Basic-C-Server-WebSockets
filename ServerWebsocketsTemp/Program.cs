// See https://aka.ms/new-console-template for more information
using ServerWebsocketsTemp;
using System.Net.WebSockets;
using System.Threading;

Console.WriteLine("Setting up...");

Thread t = new Thread(() => WebsocketController.StartWebsocket());
t.Start(); // Starts the thread

Console.WriteLine("Hello, World!");
