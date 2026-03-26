using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace MCart.Services.Product.Web.API.Middleware
{
    public class GlobalRoutePrefixConvention(string prefix): IApplicationModelConvention
    {
        public void Apply(ApplicationModel application)
        {
            foreach (var controller in application.Controllers)
            {
                // This logic finds the [Route] attribute and prepends your prefix
                foreach (var selector in controller.Selectors)
                {
                    selector.AttributeRouteModel = selector.AttributeRouteModel == null
                        ? new AttributeRouteModel(new Microsoft.AspNetCore.Mvc.RouteAttribute(prefix))
                        : AttributeRouteModel.CombineAttributeRouteModel(new AttributeRouteModel(new Microsoft.AspNetCore.Mvc.RouteAttribute(prefix)), selector.AttributeRouteModel);
                }
            }
        }
    }
}
