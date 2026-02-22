## RRerequisite
[.NET 8 SDK]
[Docker desktop]

## Build and run locally
1 ** Restore and build

donet restore
dotnert build

2. Run the service

dotnet run

3 Access Swagger to check end points

## build and run with docker container

1 Build image

docker build -t ratelimiterservive .

2. Run docker container

docker run -p 8080:8080 -p 8081:8081 ratelimiterservice

3 Access API

## API end points

-POST /clients
register a client witha rate limit

-Get /clients/{clientid}
chekc if client is allowed