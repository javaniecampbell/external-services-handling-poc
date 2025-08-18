// (Linux/Mac)
/*
#!/bin/bash
echo "Building Email System - All Components"

# Build .NET solution
echo "Building .NET solution..."
dotnet build

# Build frontend
echo "Building frontend..."
cd frontend
npm install
npm run build
cd ..

# Build admin dashboard
echo "Building admin dashboard..."
cd admin-dashboard
npm install
npm run build
cd ..

# Build and start all services with Docker Compose
echo "Starting all services with Docker Compose..."
docker-compose up --build -d

echo "All services started successfully!"
echo ""
echo "Access points:"
echo "Frontend:        http://localhost:3000"
echo "Admin Dashboard: http://localhost:3001"
echo "API:            http://localhost:5000"
echo "Functions:      http://localhost:7071"
echo "SQL Server:     localhost:1433"
echo ""
echo "To view logs: docker-compose logs -f"
echo "To stop:      docker-compose down"
*/
