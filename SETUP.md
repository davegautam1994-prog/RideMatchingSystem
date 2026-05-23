# Setup and Run Instructions

## Prerequisites

### Required Software
| Software | Version | Download Link |
|----------|---------|---------------|
| .NET SDK | 8.0 or higher | https://dotnet.microsoft.com/download |
| SQL Server | 2019+ or LocalDB | https://www.microsoft.com/sql-server/sql-server-downloads |
| Git | Latest | https://git-scm.com/downloads |
| Visual Studio 2022 / VS Code | Any | https://visualstudio.microsoft.com/ |

### Optional (for testing)
| Tool | Purpose |
|------|---------|
| Postman | API Testing |
| SQL Server Management Studio (SSMS) | Database viewing |

## Quick Setup (5 minutes)

### Method 1: Using Git Clone

```bash
# 1. Clone the repository
git clone https://github.com/YOUR_USERNAME/RideMatchingSystem.git
cd RideMatchingSystem

# 2. Restore NuGet packages
dotnet restore

# 3. Build the solution
dotnet build

# 4. Set up database
cd src/RideMatchingSystem.API

# 5. Update connection string (if needed)
# Edit appsettings.json - change connection string if not using LocalDB

# 6. Run database migrations
dotnet ef database update

# 7. Run the application
dotnet run

# 8. Open browser to
# https://localhost:5001/swagger