using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text;

namespace MCart.Services.Product.Services.Telemetry
{
    public sealed class ProductInstrumentation : IDisposable
    {
        #region Public variables

        public const string ActivitySourceName = "MCart.Product";
        public const string MeterName = "MCart.Product.Business";
        public ActivitySource ActivitySource { get; private set; }
        public Meter Meter { get; private set; }
        public Counter<long> ProductCreatedCounter { get; }
        public Counter<long> ProductViewedCounter { get; }
        public Counter<long> SearchQueryCounter { get; }

        #endregion

        #region Constructor
        public ProductInstrumentation()
        {
            ActivitySource = new ActivitySource(ActivitySourceName);
            Meter = new Meter(MeterName);

            ProductCreatedCounter = Meter.CreateCounter<long>("mcart.product.created.count");
            ProductViewedCounter = Meter.CreateCounter<long>("mcart.product.viewed.count");
            SearchQueryCounter = Meter.CreateCounter<long>("mcart.product.search.count");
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
