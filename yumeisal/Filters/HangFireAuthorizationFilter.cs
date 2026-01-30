using Hangfire.Dashboard;
using yumeisal.App_Libs;
using yumeisal.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;

namespace yumeisal.Filters
{
    public sealed class HangFireAuthorizationFilter : IDashboardAuthorizationFilter
    {
        private readonly IAuthorizationService _authorizationService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public HangFireAuthorizationFilter(IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor)
        {
            _authorizationService = authorizationService;
            _httpContextAccessor = httpContextAccessor;
        }
        public bool Authorize([NotNull] DashboardContext context)
        {
            var httpContext = context.GetHttpContext();
            bool isAuthorized = httpContext.Session.GetObject<UserInfoData>("_USERINFO") != null;
            if (!isAuthorized)
            {
                httpContext.Response.Redirect("/Home/Login");
            }
            return isAuthorized;
        }
    }
}
