using MaintenanceTracker;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace MaintenanceTracker
{
    class Program
    {
        static void Main(string[] args)
        {
            using var db = new MaintenanceContext();

            try
            {
                db.Database.EnsureCreated();
                SeedData(db);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Database error: {ex.Message}");
                return;
            }

            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== Maintenance Tracker Reports ===");
                Console.WriteLine("1. Technician Summary");
                Console.WriteLine("2. Average Completion Time");
                Console.WriteLine("3. Work Order Status Summary");
                Console.WriteLine("4. Weekly Labor Hours");
                Console.WriteLine("5. Top Performer");
                Console.WriteLine("6. Bonus Reports");
                Console.WriteLine("7. Export to CSV");
                Console.WriteLine("0. Exit");
                Console.Write("Select option: ");

                var choice = Console.ReadLine();

                Console.Clear();
                try
                {
                    switch (choice)
                    {
                        case "1": TechnicianSummary(db); break;
                        case "2": AverageCompletionTime(db); break;
                        case "3": StatusSummary(db); break;
                        case "4": WeeklyLaborHours(db); break;
                        case "5": TopPerformer(db); break;
                        case "6": BonusReports(db); break;
                        case "7": ExportToCsv(db); break;
                        case "0": return;
                        default: Console.WriteLine("Invalid choice."); break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error running report: {ex.Message}");
                }

                Console.WriteLine("\nPress ENTER to continue...");
                Console.ReadLine();
            }
        }

        // ------------------ SEEDING ------------------
        static void SeedData(MaintenanceContext db)
        {
            if (db.Technicians.Any()) return;

            var techs = new[]
            {
            new Technician { Name = "Sarah Johnson", Department = "Electrical" },
            new Technician { Name = "James Lee", Department = "Mechanical" },
            new Technician { Name = "Maria Hernandez", Department = "HVAC" },
            new Technician { Name = "David Kim", Department = "Plumbing" },
            new Technician { Name = "Emily Davis", Department = "General Maintenance" }
            };

            db.Technicians.AddRange(techs);
            db.SaveChanges();

            var rand = new Random();

            foreach (var tech in techs)
            {
                for (int i = 0; i < rand.Next(8, 16); i++)
                {
                    bool closed = rand.Next(0, 2) == 1;
                    var request = DateTime.UtcNow.AddDays(-rand.Next(1, 30));

                    db.WorkOrders.Add(new WorkOrder
                    {
                        TechnicianId = tech.TechnicianId,
                        RequestDate = request,
                        CompletionDate = closed ? request.AddDays(rand.Next(1, 5)) : null,
                        Status = closed ? "Closed" : "Open",
                        HoursWorked = Math.Round(rand.NextDouble() * 6, 1)
                    });
                }
            }

            db.SaveChanges();
        }

        // ------------------ REPORTS ------------------

        static void TechnicianSummary(MaintenanceContext db)
        {
            Console.WriteLine("=== Technician Summary ===");
            Console.WriteLine("Name                Orders   Avg Hours   Avg Days");
            Console.WriteLine("--------------------------------------------------");

            // Load technicians + their work orders into memory first
            var techs = db.Technicians
                .AsNoTracking()
                .Include(t => t.WorkOrders)
                .ToList();

            if (!techs.Any())
            {
                Console.WriteLine("No technicians found.");
                return;
            }

            var data = techs.Select(t =>
            {
                var orders = t.WorkOrders?.Count ?? 0;

                var avgHours = orders > 0
                    ? t.WorkOrders.Average(w => w.HoursWorked)
                    : 0;

                var closed = t.WorkOrders
                    .Where(w => w.CompletionDate != null);

                var avgDays = closed.Any()
                    ? closed.Average(w => (w.CompletionDate!.Value - w.RequestDate).TotalDays)
                    : 0;

                return new { t.Name, Orders = orders, AvgHours = avgHours, AvgDays = avgDays };
            }).ToList();

            foreach (var t in data)
                Console.WriteLine($"{t.Name,-18} {t.Orders,6} {t.AvgHours,10:F1} {t.AvgDays,10:F1}");

            
        }

        static void ExportToCsv(MaintenanceContext db)
        {
            // Load technicians + their work orders into memory first
            var techs = db.Technicians
                .AsNoTracking()
                .Include(t => t.WorkOrders)
                .ToList();

            if (!techs.Any())
            {
                Console.WriteLine("No technicians found.");
                return;
            }

            var data = techs.Select(t =>
            {
                var orders = t.WorkOrders?.Count ?? 0;

                var avgHours = orders > 0
                    ? t.WorkOrders.Average(w => w.HoursWorked)
                    : 0;

                var closed = t.WorkOrders
                    .Where(w => w.CompletionDate != null);

                var avgDays = closed.Any()
                    ? closed.Average(w => (w.CompletionDate!.Value - w.RequestDate).TotalDays)
                    : 0;

                return new { t.Name, Orders = orders, AvgHours = avgHours, AvgDays = avgDays };
            }).ToList();

            foreach (var t in data)
                Console.WriteLine($"{t.Name,-18} {t.Orders,6} {t.AvgHours,10:F1} {t.AvgDays,10:F1}");

            Console.Write("\nExport to CSV? (y/n): ");
            if (Console.ReadLine()?.ToLower() == "y")
            {
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                var path = Path.Combine(desktop, "TechnicianSummary.csv");

                CsvExporter.Export(
                    data.Select(t => new
                    {
                        t.Name,
                        t.Orders,
                        AvgHours = Math.Round(t.AvgHours, 2),
                        AvgDays = Math.Round(t.AvgDays, 2)
                    }),
                    path
                );

                Console.WriteLine($"CSV saved to Desktop: {path}");
            }
        }

        static void AverageCompletionTime(MaintenanceContext db)
        {
            Console.WriteLine("=== Average Completion Time (Days) ===");

            var completed = db.WorkOrders
                .AsNoTracking()
                .Include(w => w.Technician)
                .Where(w => w.CompletionDate != null)
                .ToList();

            if (!completed.Any())
            {
                Console.WriteLine("No completed work orders.");
                return;
            }

            var data = completed
                .GroupBy(w => w.Technician?.Name ?? "Unknown")
                .Select(g => new
                {
                    Technician = g.Key,
                    AvgDays = g.Average(w => (w.CompletionDate!.Value - w.RequestDate).TotalDays)
                })
                .OrderBy(x => x.Technician);

            foreach (var row in data)
                Console.WriteLine($"{row.Technician,-18} {row.AvgDays:F2} days");
        }

        static void StatusSummary(MaintenanceContext db)
        {
            Console.WriteLine("=== Work Order Status Summary ===");

            var orders = db.WorkOrders
                .AsNoTracking()
                .Include(w => w.Technician)
                .ToList();

            if (!orders.Any())
            {
                Console.WriteLine("No work orders found.");
                return;
            }

            Console.WriteLine("\nOverall:");
            var overall = orders
                .GroupBy(w => w.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() });

            foreach (var o in overall)
                Console.WriteLine($"{o.Status}: {o.Count}");

            Console.WriteLine("\nBy Technician:");
            var perTech = orders
                .GroupBy(w => new { Name = w.Technician?.Name ?? "Unknown", w.Status })
                .Select(g => new { g.Key.Name, g.Key.Status, Count = g.Count() })
                .OrderBy(x => x.Name).ThenBy(x => x.Status);

            foreach (var row in perTech)
                Console.WriteLine($"{row.Name,-18} {row.Status,-6} {row.Count}");
        }
        static void WeeklyLaborHours(MaintenanceContext db)
        {
            Console.WriteLine("=== Weekly Labor Hours ===");

            var orders = db.WorkOrders
                .AsNoTracking()
                .Select(w => new { w.RequestDate, w.HoursWorked })
                .ToList();

            if (!orders.Any())
            {
                Console.WriteLine("No work orders found.");
                return;
            }

            DateTime WeekStart(DateTime dt)
            {
                var d = dt.Date;
                return d.AddDays(-(int)d.DayOfWeek); // Sunday-start week
            }

            var data = orders
                .GroupBy(w => WeekStart(w.RequestDate))
                .Select(g => new { Week = g.Key, Hours = g.Sum(x => x.HoursWorked) })
                .OrderBy(x => x.Week);

            foreach (var row in data)
                Console.WriteLine($"Week of {row.Week:yyyy-MM-dd}: {row.Hours:F1} hours");
        }

        static void TopPerformer(MaintenanceContext db)
        {
            Console.WriteLine("=== Top Performer ===");

            var completed = db.WorkOrders
                .AsNoTracking()
                .Include(w => w.Technician)
                .Where(w => w.CompletionDate != null)
                .ToList();

            if (!completed.Any())
            {
                Console.WriteLine("No completed work orders.");
                return;
            }

            var top = completed
                .GroupBy(w => w.Technician?.Name ?? "Unknown")
                .Select(g => new
                {
                    Name = g.Key,
                    AvgDays = g.Average(w => (w.CompletionDate!.Value - w.RequestDate).TotalDays),
                    CompletedCount = g.Count()
                })
                .OrderBy(x => x.AvgDays) // lowest avg completion time
                .First();

            Console.WriteLine($"Top Performer: {top.Name} ({top.AvgDays:F1} days average)");
        }

        // ------------------ BONUS ------------------

        static void BonusReports(MaintenanceContext db)
        {
            Console.WriteLine("=== Bonus Reports ===");

            var orders = db.WorkOrders
                .AsNoTracking()
                .Include(w => w.Technician)
                .ToList();

            if (!orders.Any())
            {
                Console.WriteLine("No work orders found.");
                return;
            }

            DateTime WeekStart(DateTime dt)
            {
                var d = dt.Date;
                return d.AddDays(-(int)d.DayOfWeek);
            }

            // Week with most completed work orders
            var busiestWeek = orders
                .Where(w => w.CompletionDate != null)
                .GroupBy(w => WeekStart(w.CompletionDate!.Value))
                .OrderByDescending(g => g.Count())
                .Select(g => new { Week = g.Key, Count = g.Count() })
                .FirstOrDefault();

            if (busiestWeek != null)
                Console.WriteLine($"Busiest week: {busiestWeek.Week:yyyy-MM-dd} ({busiestWeek.Count} orders)");
            else
                Console.WriteLine("Busiest week: no completed work orders found.");

            // Overdue jobs (open > 7 days old)
            Console.WriteLine("\nOverdue Jobs (>7 days open):");
            var overdue = orders
                .Where(w => w.Status == "Open" && (DateTime.UtcNow - w.RequestDate).TotalDays > 7)
                .ToList();

            if (!overdue.Any())
            {
                Console.WriteLine("None 🎉");
                return;
            }

            foreach (var w in overdue)
                Console.WriteLine($"WO #{w.WorkOrderId} - {(w.Technician?.Name ?? "Unknown")}");
        }
    }
}
    