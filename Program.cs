using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


//define the basic structure and initialize variables

//store clients
//we kept this in memory structure for Concurrency / thread safety
var clients = new ConcurrentDictionary<string, ClientWindow>();

// END point to register client 
// POST /clients
// Body: { "clientId": "c1", "limitPerMinute": 100 }

app.MapPost("/clients", (ClientRegistration request) =>
{
    //check basic input validations
    if (string.IsNullOrWhiteSpace(request.ClientId) || request.LimitPerMinute <= 0)
        return Results.BadRequest("Invalid client ID or limit");

    //create new client window for the client

    var clientWndow = new ClientWindow(request.LimitPerMinute);

    //add if not present in registered list
    if (clients.TryAdd(request.ClientId, clientWndow))
        return Results.Ok("client registered");
    
    return Results.Conflict("client already registered");
});


//check allow request endpoint
app.MapGet("/clients/{clientId}", (string clientId) =>
{
    if (!clients.TryGetValue(clientId, out var clientWindow))
        return Results.NotFound("Client not found");

    var allowed = clientWindow.TryRequest();
    return Results.Ok(new { allowed});

});


app.Run();

//create the request and storage structure

record ClientRegistration(string ClientId, int LimitPerMinute );

/// <summary>
/// this is the structure of client requests hoding allowd liimit and request time dertails
/// </summary>
class ClientWindow
{
    /// <summary>
    /// this is the allowed number of request per minut for the client
    /// </summary>
    private readonly int _limit;


    /// <summary>
    /// this will keep track of all request timimgs as a FIFO structure
    /// </summary>
    private readonly Queue<long> _requestTimes = new Queue<long>();

    private readonly object _lock = new object();

    public ClientWindow(int limit)
    {
        _limit = limit;
    }

    /// <summary>
    /// sliding window implementation for avoiding request burst
    /// </summary>
    /// <returns></returns>
    public bool TryRequest()
    {
        //lock before processing the clients data
        lock(_lock)
        {
            //get the current time second's value in Unix seconds
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            //get the 60 seconds before time
            var windowStart = now - 60;

            //now try to remove all old entries which got expired
            while(_requestTimes.Count >0 && _requestTimes.Peek() <= windowStart)
                _requestTimes.Dequeue();

            //if there are less request in bucket than allowed letsb add and allow
            if(_requestTimes.Count<_limit)
            {
                _requestTimes.Enqueue(now);
                return true;
            }

            return false;
        }
    }
}
