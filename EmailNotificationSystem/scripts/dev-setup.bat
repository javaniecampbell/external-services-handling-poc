@echo off
REM Quick development setup script

echo 🚀 Email System Development Setup
echo ==================================

echo 📦 Installing backend dependencies...
dotnet restore

echo 📱 Installing frontend dependencies...
cd frontend
npm install
cd ..

echo 📊 Installing admin dashboard dependencies...
cd admin-dashboard  
npm install
cd ..

echo 🐳 Starting development environment...
docker-compose up -d sqlserver azurite

echo ⏳ Waiting for services to start...
timeout /t 30

echo ✅ Development environment ready!
echo.
echo 🌐 Available endpoints:
echo - API: http://localhost:5000
echo - Frontend: http://localhost:3000
echo - Admin: http://localhost:3001
echo.
echo 🚀 To start development servers:
echo - Backend: cd src/EmailSystem.API ^&^& dotnet run
echo - Functions: cd src/EmailSystem.Functions ^&^& func start  
echo - Frontend: cd frontend ^&^& npm start
echo - Admin: cd admin-dashboard ^&^& npm start
