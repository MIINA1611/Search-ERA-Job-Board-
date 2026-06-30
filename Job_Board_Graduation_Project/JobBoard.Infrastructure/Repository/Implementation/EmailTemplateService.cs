using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.AspNetCore.Hosting;

namespace JobBoard.Infrastructure.Repository.Implementation
{
    public class EmailTemplateService : IEmailTemplateService
    {
        private readonly IWebHostEnvironment _env;

        public EmailTemplateService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<string> RenderTemplateAsync(string templateName, Dictionary<string, string> placeholders)
        {
            var layoutPath = Path.Combine(_env.ContentRootPath, "EmailTemplates", "_Layout.html");
            var templatePath = Path.Combine(_env.ContentRootPath, "EmailTemplates", $"{templateName}.html");

            if (!File.Exists(layoutPath) || !File.Exists(templatePath))
                throw new FileNotFoundException($"Email template '{templateName}' not found.");

            var layoutContent = await File.ReadAllTextAsync(layoutPath);
            var templateContent = await File.ReadAllTextAsync(templatePath);

            var finalHtml = layoutContent.Replace("{{CONTENT}}", templateContent);

            // Default placeholder for TITLE if not provided
            if (!placeholders.ContainsKey("TITLE"))
                placeholders["TITLE"] = "Searchera";

            foreach (var placeholder in placeholders)
            {
                finalHtml = finalHtml.Replace($"{{{{{placeholder.Key}}}}}", placeholder.Value ?? "");
            }

            return finalHtml;
        }
    }
}
