using FrightVision.Data.Model;
using System.Xml;

namespace FrightVision.Api.Models
{
    public class SessionManifest
    {
        private readonly int MaxTags = 8;

        XmlDocument _xml;

        public SessionManifest(SessionEntity entity)
        {
            _xml = new XmlDocument();

            var root = _xml.DocumentElement;
            _xml.InsertBefore(_xml.CreateXmlDeclaration("1.0", "UTF-8", null), root);

            var sessionNode = _xml.CreateElement(string.Empty, "session", string.Empty);
            var variablesNode = _xml.CreateElement(string.Empty, "variables", string.Empty);

            _xml.AppendChild(sessionNode);
            sessionNode.AppendChild(variablesNode);

            var kvs = new Dictionary<string, string>
            {
                { "CurrentSystem", "FrightVision" },
                { "SessionID", entity.SessionCode },
                { "SessionValid", "0" },
                { "SessionOpened", entity.Start.ToString() ?? string.Empty },
                { "SessionClosed", entity.End.ToString() ?? string.Empty },
                { "PaymentAt", entity.PaymentAt.ToString() ?? string.Empty }
            };

            var tags = entity.Tags?.Select(t => t.EPC).Distinct().ToArray();

            for (int i = 1; i <= MaxTags; i++)
            {
                var epc = (i <= tags?.Length) ? tags[i - 1] : string.Empty;

                kvs.Add($"Tag{i}", epc);
            }

            kvs.Add("UserEmail", entity.Email ?? string.Empty);
            kvs.Add("UserSMS", entity.TelephoneNumber ?? string.Empty);

            foreach (var kv in kvs)
            {
                var variable = _xml.CreateElement("variable");
                variable.SetAttribute("name", kv.Key);
                variable.SetAttribute("value", kv.Value);
                variablesNode.AppendChild(variable);
            }
        }

        public void Save(string outputFile)
        {
                _xml.Save(outputFile);                
        }
    }
}
