using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Xml.Linq;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;

namespace DataverseAgentReadiness.Tests.Fixtures
{
    /// <summary>Simulates the definitions of a Dataverse environment: an update replaces the whole definition, as the real one does.</summary>
    internal sealed class FakeMetadataStore
    {
        private readonly Dictionary<string, MetadataBase> latest = new Dictionary<string, MetadataBase>();
        private readonly Dictionary<string, MetadataBase> published = new Dictionary<string, MetadataBase>();

        /// <summary>Every request received, in order.</summary>
        public List<OrganizationRequest> Requests { get; } = new List<OrganizationRequest>();

        /// <summary>Called before a request is answered; may throw.</summary>
        public Action<OrganizationRequest> Before { get; set; } = request => { };

        /// <summary>Changes a definition while it is saved.</summary>
        public Action<MetadataBase> OnSave { get; set; } = component => { };

        /// <summary>Requests that change or publish something.</summary>
        public IEnumerable<OrganizationRequest> Writes => Requests.Where(r => r is UpdateAttributeRequest || r is UpdateEntityRequest || r is PublishXmlRequest);

        public FakeOrganizationService Service => new FakeOrganizationService { OnExecute = Execute };

        public void AddTable(string name, Guid id, params AttributeMetadata[] attributes)
        {
            var entity = new EntityMetadata { LogicalName = name, MetadataId = id, SchemaName = name, DisplayName = new Label(name, 1033), Description = new Label() };
            Set(entity, nameof(EntityMetadata.IsCustomEntity), true);
            Add(name, entity);
            foreach (var attribute in attributes)
            {
                Set(attribute, nameof(AttributeMetadata.IsCustomAttribute), true);
                Set(attribute, nameof(AttributeMetadata.IsValidForRead), true);
                Add(name + "." + attribute.LogicalName, attribute);
            }
        }

        /// <summary>Latest definition, published or not; "table" or "table.column".</summary>
        public T Get<T>(string name) where T : MetadataBase => (T)latest[name];

        public void Remove(string name) => latest.Remove(name);

        /// <summary>Sets a property whose setter is not public.</summary>
        public static void Set(MetadataBase component, string property, object value) => component.GetType().GetProperty(property).SetValue(component, value);

        public OrganizationResponse Execute(OrganizationRequest request)
        {
            Requests.Add(request);
            Before(request);
            switch (request)
            {
                case RetrieveAttributeRequest r:
                    return new RetrieveAttributeResponse { Results = { ["AttributeMetadata"] = Clone(Find(r.RetrieveAsIfPublished, r.EntityLogicalName + "." + r.LogicalName)) } };
                case RetrieveEntityRequest r:
                    return new RetrieveEntityResponse { Results = { ["EntityMetadata"] = GetEntity(r) } };
                case UpdateAttributeRequest r:
                    Save(r.EntityName + "." + r.Attribute.LogicalName, r.Attribute);
                    return new UpdateAttributeResponse();
                case UpdateEntityRequest r:
                    Save(r.Entity.LogicalName, r.Entity);
                    return new UpdateEntityResponse();
                case PublishXmlRequest r:
                    Publish(XDocument.Parse(r.ParameterXml).Descendants("entity").Single().Value);
                    return new PublishXmlResponse();
                default:
                    throw new NotSupportedException(request.GetType().Name);
            }
        }

        private void Add(string name, MetadataBase component)
        {
            Set(component, "IsManaged", false);
            Set(component, "IsCustomizable", new BooleanManagedProperty(true));
            latest[name] = component;
            published[name] = Clone(component);
        }

        private EntityMetadata GetEntity(RetrieveEntityRequest request)
        {
            var name = request.LogicalName ?? published.Single(p => p.Value is EntityMetadata && p.Value.MetadataId == request.MetadataId).Key;
            var entity = (EntityMetadata)Clone(Find(request.RetrieveAsIfPublished, name));
            if ((request.EntityFilters & EntityFilters.Attributes) != 0)
            {
                Set(entity, nameof(EntityMetadata.Attributes),
                    published.Where(p => p.Key.StartsWith(name + ".", StringComparison.Ordinal)).Select(p => (AttributeMetadata)Clone(p.Value)).ToArray());
            }

            return entity;
        }

        private MetadataBase Find(bool asIfPublished, string name)
        {
            return (asIfPublished ? latest : published).TryGetValue(name, out var component) ? component : throw new InvalidOperationException("Could not find " + name);
        }

        private void Save(string name, MetadataBase component)
        {
            var copy = Clone(component);
            Set(copy, "ModifiedOn", DateTime.UtcNow);
            OnSave(copy);
            latest[name] = copy;
        }

        private void Publish(string table)
        {
            foreach (var name in latest.Keys.Where(k => k == table || k.StartsWith(table + ".", StringComparison.Ordinal)).ToList())
                published[name] = Clone(latest[name]);
        }

        private static MetadataBase Clone(MetadataBase component)
        {
            var serializer = new DataContractSerializer(component.GetType());
            using (var stream = new MemoryStream())
            {
                serializer.WriteObject(stream, component);
                stream.Position = 0;
                return (MetadataBase)serializer.ReadObject(stream);
            }
        }
    }
}
