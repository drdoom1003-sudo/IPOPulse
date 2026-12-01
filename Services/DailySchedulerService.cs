
namespace IPOPulse.Services
{
    public class DailySchedulerService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;

        public DailySchedulerService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

            while (!stoppingToken.IsCancellationRequested)
            {
                DateTime now = TimeZoneInfo.ConvertTime(DateTime.Now, tz);

                var targetTimes = new[]
                {
                    new TimeSpan(15, 0, 0),
                    new TimeSpan(15, 5, 0), 
                    new TimeSpan(15, 10, 0),
                };

                TimeSpan nextDelay = TimeSpan.MaxValue;
                Func<Task>? taskToRun = null;

                foreach (var target in targetTimes)
                {
                    TimeSpan delay = target - now.TimeOfDay;
                    if (delay < TimeSpan.Zero)
                        delay = delay.Add(TimeSpan.FromDays(1));

                    if (delay < nextDelay)
                    {
                        nextDelay = delay;

                        // Set task based on time with scoped service resolution
                        taskToRun = target switch
                        {
                            _ when target == targetTimes[0] => async () =>
                            {
                                using var scope = _serviceProvider.CreateScope();
                                var service = scope.ServiceProvider.GetRequiredService<IpoDataService>();
                                await service.FetchAndSaveIpoData();
                            }
                            ,
                            _ when target == targetTimes[1] => async () =>
                            {
                                using var scope = _serviceProvider.CreateScope();
                                var service = scope.ServiceProvider.GetRequiredService<MarketDataService>();
                                await service.GetMarketData();
                            }
                            ,
                            _ when target == targetTimes[2] => async () =>
                            {
                                using var scope = _serviceProvider.CreateScope();
                                var service = scope.ServiceProvider.GetRequiredService<AlertService>();
                                await service.UpdateCurrentPrice();
                            }
                            ,
                            _ => null
                        };
                    }
                }

                if (taskToRun != null)
                {
                    await Task.Delay(nextDelay, stoppingToken);
                    await taskToRun();
                }
                else
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
        }
    }
}
