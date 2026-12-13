using Autofac;
using GMForce.Emails.Models;
using Gmf.Marush.Care.Infrastructure.Injection.Configuration;
using Gmf.Marush.Care.Services;
using GMForce.Bricks.Configuration;
using GMForce.Bricks.Initialization.Injection;
using GMForce.Bricks.Security;
using Microsoft.Extensions.Configuration;

namespace Gmf.Marush.Care.Infrastructure.Injection.Modules;
public class ConfigurationModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<OAuthSettings>("Smtp"));
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<MailApplicationSettings>("Smtp:Application"));
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<ContactSettings>("ContactInformation"));
        builder.SingleSelfRegistration(c => GetSiteSettings(c.Resolve<IConfiguration>()));
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<DeveloperContact>("Developer"));
        builder.SingleSelfRegistration(c => c.Resolve<IConfiguration>().ResolveFrom<CaptchaSettings>("Captcha"));
        builder.SingleSelfRegistration(c => GetJwtSettings(c.Resolve<IConfiguration>()));
    }

    public static SiteSettings GetSiteSettings(IConfiguration configuration) => configuration.ResolveFrom<SiteSettings>("Site");

    public static JwtSettings GetJwtSettings(IConfiguration configuration) => configuration.ResolveFrom<JwtSettings>("Jwt");
}
