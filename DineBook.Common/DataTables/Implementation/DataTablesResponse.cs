using DineBook.Common.DataTables.Core;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace DineBook.Common.DataTables.Implementation
{
    public class DataTablesResponse : IDataTablesResponse
    {
        private static readonly JsonSerializerOptions JsonSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumDisplayConverter() }
        };

        public int Draw { get; protected set; }

        public string Error { get; protected set; }

        public int TotalRecords { get; protected set; }

        public int TotalRecordsFiltered { get; protected set; }

        public object Data { get; protected set; }

        public IDictionary<string, object> AdditionalParameters { get; protected set; }

        public override string ToString()
        {
            using var stream = new MemoryStream();
            using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });

            writer.WriteStartObject();
            writer.WriteNumber(DataTablesConfiguration.Options.ResponseNameConvention.Draw, Draw);

            if (IsSuccessResponse())
            {
                writer.WriteNumber(DataTablesConfiguration.Options.ResponseNameConvention.TotalRecords, TotalRecords);
                writer.WriteNumber(DataTablesConfiguration.Options.ResponseNameConvention.TotalRecordsFiltered, TotalRecordsFiltered);
                writer.WritePropertyName(DataTablesConfiguration.Options.ResponseNameConvention.Data);
                JsonSerializer.Serialize(writer, Data, JsonSerializerOptions);
            }
            else
            {
                writer.WriteString(DataTablesConfiguration.Options.ResponseNameConvention.Error, Error);
            }

            if (DataTablesConfiguration.Options.IsResponseAdditionalParametersEnabled && AdditionalParameters != null)
            {
                foreach (var keypair in AdditionalParameters)
                {
                    writer.WritePropertyName(keypair.Key);
                    JsonSerializer.Serialize(writer, keypair.Value, JsonSerializerOptions);
                }
            }

            writer.WriteEndObject();
            writer.Flush();

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private bool IsSuccessResponse()
        {
            return Data != null && string.IsNullOrWhiteSpace(Error);
        }

        public DataTablesResponse(int draw, string errorMessage)
            : this(draw, errorMessage, null) { }

        public DataTablesResponse(int draw, string errorMessage, IDictionary<string, object> additionalParameters)
        {
            Draw = draw;
            Error = errorMessage;
            AdditionalParameters = additionalParameters;
        }

        public DataTablesResponse(int draw, int totalRecords, int totalRecordsFiltered, object data)
            : this(draw, totalRecords, totalRecordsFiltered, data, null) { }

        public DataTablesResponse(int draw, int totalRecords, int totalRecordsFiltered, object data, IDictionary<string, object> additionalParameters)
        {
            Draw = draw;
            TotalRecords = totalRecords;
            TotalRecordsFiltered = totalRecordsFiltered;
            Data = data;
            AdditionalParameters = additionalParameters;
        }

        public static DataTablesResponse Create(IDataTablesRequest request, int totalRecords, int totalRecordsFiltered, object data)
        {
            return Create(request, totalRecords, totalRecordsFiltered, data, null);
        }

        public static DataTablesResponse Create(IDataTablesRequest request, int totalRecords, int totalRecordsFiltered, object data, IDictionary<string, object> additionalParameters)
        {
            return request == null || DataTablesConfiguration.Options.IsDrawValidationEnabled && request.Draw < 1
                ? null
                : new DataTablesResponse(request.Draw, totalRecords, totalRecordsFiltered, data, additionalParameters);
        }

        public static DataTablesResponse Create(IDataTablesRequest request, string errorMessage)
        {
            return Create(request, errorMessage, null);
        }

        public static DataTablesResponse Create(IDataTablesRequest request, string errorMessage, IDictionary<string, object> additionalParameters)
        {
            return request == null || DataTablesConfiguration.Options.IsDrawValidationEnabled && request.Draw < 1
                ? null
                : new DataTablesResponse(request.Draw, errorMessage, additionalParameters);
        }
    }
}