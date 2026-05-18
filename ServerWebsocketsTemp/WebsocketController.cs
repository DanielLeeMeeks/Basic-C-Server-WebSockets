using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace ServerWebsocketsTemp
{
    public static class WebsocketController
    {
        private static List<User> users = new List<User>();
        private static string ip = "0.0.0.0";
        private static string port = "5000";

        public static void StartWebsocket(string ip = "0.0.0.0", string port = "5000")
        {
            WebsocketController.ip = ip;
            WebsocketController.port = port;
            

            //TODO: Cloudflare Tunnel

            var builder = WebApplication.CreateBuilder();
            var app = builder.Build();

            app.UseWebSockets();

            var sockets = new List<WebSocket>();

            #region Pages
            app.MapGet("/{page?}", async (string? page) =>
            {
            page ??= "index";

            string path = Path.Combine("Pages", $"{page}.html");

            if (!File.Exists(path))
                return Results.NotFound("Page not found");

            string html = await File.ReadAllTextAsync(path);
            html = ReplaceWebpageString(html);

                return Results.Content(html, "text/html");
            });
            #endregion

            app.Map("/ws", async context =>
            {
                if (context.WebSockets.IsWebSocketRequest)
                {
                    var socket = await context.WebSockets.AcceptWebSocketAsync();
                    sockets.Add(socket);
                    Console.WriteLine("Client connected. Total clients: " + sockets.Count);

                    var buffer = new byte[1024 * 4];

                    try
                    {
                        while (socket.State == WebSocketState.Open)
                        {
                            var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                            if (result.MessageType == WebSocketMessageType.Close)
                                break;

                            var msg = Encoding.UTF8.GetString(buffer, 0, result.Count);
                            var currentUser = GetUserFromSocket(socket);

                            Console.WriteLine("Received: " + msg);

                            #region Message Decode

                            if (msg.ToLower().StartsWith("/id"))
                            {
                                User newUser = new User(socket, msg.Split(' ')[1]);
                                users.Add(newUser);
                                SendMessageToUser(newUser, "You have been added to the users list.");
                            }
                            else if (msg.ToLower().StartsWith("/setname"))
                            {
                                string newName = msg.Replace("/setname " + currentUser.id + " ", "");
                                SendMessageToAllUsers(currentUser.username + " renamed themself to " + newName);
                                currentUser.SetUsername(newName);
                            }
                            else if (msg.ToLower().StartsWith("/color"))
                            {
                                string newColor = msg.Replace("/color " + currentUser.id + " ", "");
                                SendMessageToAllUsers(newColor, currentUser.username, "color");
                            }
                            else if (msg.ToLower().StartsWith("/chat"))
                            {
                                string chatMessage = msg.Replace("/chat " + currentUser.id + " ", "");
                                SendMessageToAllUsers(chatMessage, currentUser.username, "chat");
                            }

                            #endregion
                        }
                    }
                    catch (WebSocketException wsex)
                    {
                        Console.WriteLine($"WebSocket error: {wsex.Message}");
                    }
                    finally
                    {
                        if (socket.State != WebSocketState.Closed)
                        {
                            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by server", CancellationToken.None);
                        }

                        User currentUser = GetUserFromSocket(socket);
                        if (currentUser != null) { users.Remove(currentUser); }

                        sockets.Remove(socket); // Remove user's socket from sockets list.
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by server", CancellationToken.None);
                        Console.WriteLine("Client disconnected. Total clients: " + sockets.Count);
                    }
                }
                else
                {
                    context.Response.StatusCode = 400;
                }
            });

            app.Lifetime.ApplicationStopped.Register(() =>
            {
                //TODO: Close tunnel
                //tunnel.StopTunnel(); // Stop when app is shutting down
            });

            app.Run("http://" + ip + ":" + port);
        }

        #region Send Message

        public static void SendMessageToAllUsers(string message, string sender = "[SERVER]", string type = "message")
        {
            foreach (User user in users)
            {
                SendMessageToUser(user, message, sender, type);
            }
        }

        public static void SendMessageToUser(WebSocket websocket, string message, string sender = "[SERVER]", string type = "message")
        {
            string json = "{\"type\": \"" + type + "\", \"sender\": \"" + sender + "\", \"message\": \"" + message + "\"}";
            var msgBytes = Encoding.UTF8.GetBytes(json);
            websocket.SendAsync(msgBytes, WebSocketMessageType.Text, true, CancellationToken.None);
        }
        
        public static void SendMessageToUser(User user, string message, string sender = "[SERVER]", string type = "message")
        {
            SendMessageToUser(user.webSocket, message, sender, type);
        }

        #endregion

        public static string ReplaceWebpageString(string input)
        {
            if (ip == "0.0.0.0") { ip = "localhost"; }
            input = input.Replace("@replaceIp@", "http://" + ip + ":" + port);

            return input;
        }

        public static User GetUserFromSocket(WebSocket webSocket)
        {
            foreach (User user in users)
            {
                if (webSocket == user.webSocket)
                {
                    return user;
                }
            }
            //throw new Exception(webSocket.ToString() + " is not connected to a user.");
            return null;
        }

    }
}
