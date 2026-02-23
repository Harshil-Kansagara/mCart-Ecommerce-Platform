using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace MCart.Services.User.Services.Telemetry
{
    public sealed class UserInstrumentation : IDisposable
    {
        #region Public variables

        public const string ActivitySourceName = "MCart.User.Auth";
        public const string MeterName = "MCart.User.Business";

        public ActivitySource ActivitySource { get; private set;  }

        public Meter Meter { get; private set; }

        public Counter<long> UserRegisteredCounter { get; private set; }

        public Counter<long> LoginFailureCounter { get; private set; }

        public Counter<long> PasswordResetRequestedCounter { get; private set; }
        #endregion

        #region Constructor
        public UserInstrumentation()
        {
            ActivitySource = new ActivitySource(ActivitySourceName);

            Meter = new Meter(MeterName);

            UserRegisteredCounter = Meter.CreateCounter<long>("MCart.User.Registered.Count");
            LoginFailureCounter = Meter.CreateCounter<long>("MCart.User.Login.Failure.Count");
            PasswordResetRequestedCounter = Meter.CreateCounter<long>("MCart.User.Password.Reset.Count");
        }
        #endregion

        #region Public methods
        public void Dispose()
        {
            ActivitySource.Dispose();
            Meter.Dispose();
        }
        #endregion
    }
}
