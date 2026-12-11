using Autofac;
using Gmf.Mail.Common.Models;
using Gmf.Marush.Care.Infrastructure.Injection.Configuration;
using Gmf.Marush.Care.Services;
using Gmf.Net.Core.Common.Configuration;
using Gmf.Net.Core.Common.Initialization.Injection;
using Gmf.Net.Core.Common.Security;
using Microsoft.Extensions.Configuration;

namespace Gmf.Marush.Care.Infrastructure.Injection.Modules;
public class ConfigurationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<SmtpSettings>("Smtp"));
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<ContactSettings>("ContactInformation"));
        builder.SingleSelfRegistration(c => GetSiteSettings(c.Resolve<IConfiguration>()));
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<DeveloperContact>("Developer"));
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<CaptchaSettings>("Captcha"));
        builder.SingleSelfRegistration(c => GetJwtSettings(c.Resolve<IConfiguration>()));
    }

    public static SiteSettings GetSiteSettings(IConfiguration configuration) => configuration.ResolveFrom<SiteSettings>("Site");

    public static JwtSettings GetJwtSettings(IConfiguration configuration) => configuration.ResolveFrom<JwtSettings>("Jwt");
}
