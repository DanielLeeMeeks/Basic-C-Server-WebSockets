using System.Net.WebSockets;

public class User
{
    public WebSocket webSocket;
    public string username;
    public string id;

    public User(WebSocket webSocket, string id)
    {
        this.webSocket = webSocket;
        SetId(id);
        SetUsername("User " + id);
    }

    public void SetUsername(string username) { this.username = username; }
    public void SetId(string id) { this.id = id; }
}