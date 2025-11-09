# LBDemo - High-Performance Layer 4 Load Balancer

A TCP load balancer built with .NET 9, featuring health checks, round-robin distribution, and  unit testing.

LBDemo
LBDemo.Tests
---

---

## 🏁 Quick Start

### **Prerequisites**
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- Windows, Linux, or macOS

### **Clone the Repository**
```bash
git clone https://github.com/anary/LBDemo.git
cd LBDemo
```

### **Configure Backend Servers**
Edit `LBDemo/appsettings.json`:
```json
{
  "LoadBalancer": {
  "Port": 8080
  },
  "BackendServers": [
    { "Host": "127.0.0.1", "Port": 8001 },
    { "Host": "127.0.0.1", "Port": 8002 },
    { "Host": "127.0.0.1", "Port": 8003 }
  ]
}
```

### **Run the Load Balancer**
```bash
dotnet run --project LBDemo
```
create backend servers for testing:
python -m http.server 8001
python -m http.server 8002
python -m http.server 8003
---
PowerShell command to fire up lightweight requests to test load balancing:
1..50 | ForEach-Object -Parallel { curl http://localhost:8080 } -ThrottleLimit 50


---

**Made with ❤️ using .NET 9**