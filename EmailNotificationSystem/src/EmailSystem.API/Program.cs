using EmailSystem.API.Services;
using EmailSystem.Data;
using Microsoft.EntityFrameworkCore;
using Azure.Messaging.ServiceBus;
using SharedServices.Email.Abstractions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
