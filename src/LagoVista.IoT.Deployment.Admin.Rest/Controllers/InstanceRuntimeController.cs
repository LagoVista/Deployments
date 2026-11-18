// --- BEGIN CODE INDEX META (do not edit) ---
// ContentHash: a068cf4396fe7c09b0ef0511081101808d18f8546fbdeca73f1a53ccc3ba4729
// IndexVersion: 2
// --- END CODE INDEX META ---
using LagoVista.Core.Exceptions;
using LagoVista.Core.Interfaces;
using LagoVista.Core.Models;
using LagoVista.Core.Validation;
using LagoVista.IoT.Deployment.Admin;
using LagoVista.IoT.Deployment.Admin.Interfaces;
using LagoVista.IoT.Deployment.Admin.Models;
using LagoVista.IoT.Deployment.Models.Settings;
using LagoVista.IoT.Logging.Loggers;
using LagoVista.IoT.Logging.Models;
using LagoVista.UserAdmin.Interfaces.Repos.Orgs;
using LagoVista.UserAdmin.Managers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Macs;
using Org.BouncyCastle.Crypto.Parameters;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LagoVista.UserAdmin.Interfaces.Managers;
using LagoVista.IoT.DeviceManagement.Models;
using LagoVista.IoT.Deployment.Models;
using LagoVista.AI;
using LagoVista.IoT.Deployment.Admin.Repos;
using LagoVista.AspNetCore.Identity.Managers;
using System.Security.Claims;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using LagoVista.Core.Models.UIMetaData;
using LagoVista.IoT.Deployment.Admins;
using LagoVista.IoT.DeviceManagement.Core.Models;
using LagoVista.IoT.DeviceManagement.Core;
using LagoVista.IoT.DeviceManagement.Core.Managers;
using LagoVista.IoT.DeviceManagement.Core.Repos;
using LagoVista.MediaServices.Interfaces;
using LagoVista.AI.Interfaces.Managers;
using LagoVista.Core;
using LagoVista.Web.Common.Security;


namespace LagoVista.IoT.Deployment.Admin.Rest.Controllers
{
    public class InstanceRuntimeController : Controller
    {
        private readonly IDeploymentInstanceManager _instanceManager;
        private readonly ISecureStorage _secureStorage;
        private readonly IDeploymentHostManager _hostManager;
        private readonly IRuntimeTokenManager _runtimeTokenManager;
        private readonly IAppUserManagerReadOnly _userManager;
        private readonly IOrgUserRepo _orgUserRepo;
        private readonly UserAdmin.Interfaces.Managers.IEmailSender _emailSender;
        private readonly ISmsSender _smsSender;
        private readonly IServiceTicketCreator _ticketCreator;
        private readonly IDistributionManager _distroManager;
        private readonly IModelManager _modelManager;
        private readonly IDeploymentInstanceRepo _instanceRepo;
        private readonly IRemoteServiceManager _remoteServiceManager;
        private readonly IDeviceErrorHandler _deviceErrorHandler;
        private readonly IDeviceManager _deviceManager;
        private readonly IMediaServicesManager _mediaServicesManager;
        private readonly INotificationSender _notificationSender;
        private readonly IAdminLogger _logger;
        private readonly ISignedRequestHttpValidator _signedRequestValidator;
        private readonly IUsageMetricsManager _usageMetricsManager;
        private readonly INotificationPublisher _runtimeNotificationPublisher;
        private readonly IDeviceRepositoryManager _deviceRepositoryManager;
        private readonly IDeviceGroupManager _deviceGroupManager;
        private readonly IDeviceConnectionEventRepo _deviceConnectionEventRepo;
        private readonly IDeviceProximityObservationRepo _deviceProximityObservationRepo;
        private readonly IDeviceAccountTransactionRepo _deviceAccountTransactionRepo;
        private readonly IDeviceStatusChangeRepo _deviceStatusChangeRepo;
        private readonly ISensorDataArchiveRepo _sensorDataArchiveRepo;
        private readonly IDeviceExceptionRepo _deviceExceptionRepo;
        private readonly IDeviceArchiveRepo _deviceArchiveRepo;
        private readonly IRuntimePemRepo _runtimePemRepo;
        private readonly IRuntimeDeviceMediaRepo _runtimeDeviceMediaRepo;
        private readonly IRuntimeLogRepo _runtimeLogRepo;

        public const string REQUEST_ID = "X-Nuviot-Runtime-Request-Id";
        public const string ORG_ID = "X-Nuviot-Orgid";
        public const string ORG = "X-Nuviot-Org";
        public const string USER_ID = "X-Nuviot-Userid";
        public const string USER = "X-Nuviot-User"; 
        public const string INSTANCE_ID = "X-Nuviot-Instanceid";
        public const string INSTANCE = "X-Nuviot-Instance";
        public const string DATE = "X-Nuviot-Date";
        public const string VERSION = "X-Nuviot-Version";

        public InstanceRuntimeController(IDeploymentInstanceManager instanceManager, IRuntimeTokenManager runtimeTokenManager, ISignedRequestHttpValidator signedRequestValidator,
            IOrgUserRepo orgUserRepo, IAppUserManagerReadOnly userManager, IDeploymentHostManager hostManager, IDeploymentInstanceRepo instanceRepo,
            IServiceTicketCreator ticketCreator, UserAdmin.Interfaces.Managers.IEmailSender emailSender, ISmsSender smsSendeer,IDeviceManager deviceManager, INotificationSender notificationSender,
            IDistributionManager distroManager, IModelManager modelManager, ISecureStorage secureStorage, IAdminLogger logger, IMediaServicesManager mediaServicesManager, IAdminLogger adminLogger,
            IDeviceErrorHandler deviceErrorHandler, IRemoteServiceManager remoteServiceManager, IUsageMetricsManager usageMetricsManager, INotificationPublisher runtimeNotificationPublisher,
            IDeviceRepositoryManager deviceRepositoryManager, IDeviceGroupManager deviceGroupManager, IDeviceConnectionEventRepo deviceConnectionEventRepo, IDeviceProximityObservationRepo deviceProximityObservationRepo, IDeviceStatusChangeRepo deviceStatusChangeRepo,
            ISensorDataArchiveRepo sensorDataArchiveRepo, IDeviceExceptionRepo deviceExceptionRepo, IDeviceArchiveRepo deviceArchiveRepo, IDeviceAccountTransactionRepo deviceAccountTransactionRepo,
            IRuntimePemRepo runtimePemRepo, IRuntimeDeviceMediaRepo runtimeDeviceMediaRepo, IRuntimeLogRepo runtimeLogRepo)
        {
            this._instanceRepo = instanceRepo ?? throw new ArgumentNullException(nameof(instanceRepo));
            this._ticketCreator = ticketCreator ?? throw new ArgumentNullException(nameof(ticketCreator));
            this._userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
            this._orgUserRepo = orgUserRepo ?? throw new ArgumentNullException(nameof(orgUserRepo));
            this._instanceManager = instanceManager ?? throw new ArgumentNullException(nameof(instanceManager));
            this._secureStorage = secureStorage ?? throw new ArgumentNullException(nameof(secureStorage));
            this._runtimeTokenManager = runtimeTokenManager ?? throw new ArgumentNullException(nameof(runtimeTokenManager));
            this._hostManager = hostManager ?? throw new ArgumentNullException(nameof(hostManager));
            this._emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
            this._distroManager = distroManager ?? throw new ArgumentNullException(nameof(distroManager));
            this._smsSender = smsSendeer ?? throw new ArgumentNullException(nameof(smsSendeer));
            this._modelManager = modelManager ?? throw new ArgumentNullException(nameof(modelManager));
            this._remoteServiceManager = remoteServiceManager ?? throw new ArgumentNullException(nameof(remoteServiceManager));
            this._deviceErrorHandler = deviceErrorHandler ?? throw new ArgumentNullException(nameof(deviceErrorHandler));
            this._deviceManager = deviceManager ?? throw new ArgumentNullException(nameof(deviceManager));
            this._mediaServicesManager = mediaServicesManager ?? throw new ArgumentNullException(nameof(mediaServicesManager));
            this._notificationSender = notificationSender ?? throw new ArgumentNullException(nameof(notificationSender));
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this._signedRequestValidator = signedRequestValidator ?? throw new ArgumentNullException(nameof(signedRequestValidator));
            this._usageMetricsManager = usageMetricsManager ?? throw new ArgumentNullException(nameof(usageMetricsManager));
            this._runtimeNotificationPublisher = runtimeNotificationPublisher ?? throw new ArgumentNullException(nameof(runtimeNotificationPublisher));
            this._deviceRepositoryManager = deviceRepositoryManager ?? throw new ArgumentNullException(nameof(deviceRepositoryManager));
            this._deviceGroupManager = deviceGroupManager ?? throw new ArgumentNullException(nameof(deviceGroupManager));
            this._deviceConnectionEventRepo = deviceConnectionEventRepo ?? throw new ArgumentNullException(nameof(deviceConnectionEventRepo));
            this._deviceProximityObservationRepo = deviceProximityObservationRepo ?? throw new ArgumentNullException(nameof(deviceProximityObservationRepo));
            this._deviceAccountTransactionRepo = deviceAccountTransactionRepo ?? throw new ArgumentNullException(nameof(deviceAccountTransactionRepo));
            this._deviceStatusChangeRepo = deviceStatusChangeRepo ?? throw new ArgumentNullException(nameof(deviceStatusChangeRepo));
            this._sensorDataArchiveRepo = sensorDataArchiveRepo ?? throw new ArgumentNullException(nameof(sensorDataArchiveRepo));
            this._deviceExceptionRepo = deviceExceptionRepo ?? throw new ArgumentNullException(nameof(deviceExceptionRepo));
            this._deviceArchiveRepo = deviceArchiveRepo ?? throw new ArgumentNullException(nameof(deviceArchiveRepo));
            this._runtimePemRepo = runtimePemRepo ?? throw new ArgumentNullException(nameof(runtimePemRepo));
            this._runtimeDeviceMediaRepo = runtimeDeviceMediaRepo ?? throw new ArgumentNullException(nameof(runtimeDeviceMediaRepo));
            this._runtimeLogRepo = runtimeLogRepo ?? throw new ArgumentNullException(nameof(runtimeLogRepo));
        }


        private string GetHeader(HttpRequest request, String header)
        {
            if(Request.Headers.ContainsKey(header))
            {
                return Request.Headers[header];
            }
            else if(Request.Headers.ContainsKey(header.ToLower()))
            {
                return Request.Headers[header.ToLower()];
            }

            throw new NotAuthorizedException($"Missing request id header: {header}");
        }

        protected async Task ValidateRequest(HttpRequest request)
        {
            var orgId = GetHeader(request, ORG_ID);
            var org = GetHeader(request, ORG);
            var userId = GetHeader(request, USER_ID);
            var user = GetHeader(request, USER);
            var instanceId = GetHeader(request, INSTANCE_ID);
            var instanceName = GetHeader(request, INSTANCE);

            UserEntityHeader = EntityHeader.Create(userId, user);
            OrgEntityHeader = EntityHeader.Create(orgId, org);

            var session = _signedRequestValidator.TryValidateRuntimeSession(request);
            if (session.Successful)
            {
                var sessionClaims = new List<Claim>
                {
                    new Claim(ClaimsFactory.CurrentUserId, userId),
                    new Claim(ClaimsFactory.CurrentOrgId, orgId),
                    new Claim(ClaimsFactory.HostId, session.HostId ?? String.Empty),
                    new Claim(ClaimsFactory.InstanceId, instanceId)
                };

                InstanceEntityHeader = EntityHeader.Create(instanceId, instanceName);
                HttpContext.User.AddIdentity(new ClaimsIdentity(sessionClaims, "host_instance_session"));
                return;
            }

            var instance = await _instanceRepo.GetReadOnlyInstanceAsync(instanceId);
            var key1 = await _secureStorage.GetSecretAsync(OrgEntityHeader, instance.SharedAccessKeySecureId1, UserEntityHeader);
            if (!key1.Successful) throw new Exception(key1.Errors.First().Message);
            var key2 = await _secureStorage.GetSecretAsync(OrgEntityHeader, instance.SharedAccessKeySecureId2, UserEntityHeader);
            if (!key2.Successful) throw new Exception(key2.Errors.First().Message);

            var validation = _signedRequestValidator.ValidateRuntimeInstanceHttpV1(request, key1.Result, key2.Result);
            if (!validation.Successful)
            {
                throw new NotAuthorizedException($"Runtime request signature validation failed: {validation.ErrorCode} - {validation.ErrorMessage}");
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimsFactory.CurrentUserId, userId),
                new Claim(ClaimsFactory.CurrentOrgId, orgId),
                new Claim(ClaimsFactory.HostId, instance.PrimaryHost.Id),
                new Claim(ClaimsFactory.InstanceId, instanceId)
            };

            InstanceEntityHeader = instance.ToEntityHeader();
            HttpContext.User.AddIdentity(new ClaimsIdentity(claims, "host_instance_signature"));

            _signedRequestValidator.IssueRuntimeSession(
                request,
                HttpContext.Response,
                instance.PrimaryHost.Id,
                TimeSpan.FromMinutes(5));
        }

        protected EntityHeader OrgEntityHeader { get; private set; }
        protected EntityHeader UserEntityHeader { get; private set; }
        protected EntityHeader InstanceEntityHeader { get; private set; }

        /// <summary>
        /// Runtime Controller - Request a key for a run time.
        /// </summary>
        /// <param name="keyid"></param>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/key/{keyid}")]
        public async Task<InvokeResult<string>> RequestKeyAsync(string keyid)
        {
            await ValidateRequest(HttpContext.Request);
            return await _instanceManager.GetKeyAsync(keyid, InstanceEntityHeader, OrgEntityHeader);
        }

        private Task<DeviceRepository> GetRuntimeDeviceRepositoryAsync()
        {
            return _deviceRepositoryManager.GetDeviceRepositoryForInstanceAsync(
                InstanceEntityHeader.Id,
                OrgEntityHeader,
                UserEntityHeader);
        }

        [HttpGet("/api/runtime-data/device/by-device-id/{deviceId}")]
        public async Task<InvokeResult<Device>> GetRuntimeDeviceByDeviceIdAsync(string deviceId)
        {
            await ValidateRequest(HttpContext.Request);
            var repo = await GetRuntimeDeviceRepositoryAsync();
            return await _deviceManager.GetDeviceByDeviceIdAsync(repo, deviceId, OrgEntityHeader, UserEntityHeader);
        }

        [HttpGet("/api/runtime-data/device/by-id/{id}")]
        public async Task<InvokeResult<Device>> GetRuntimeDeviceByIdAsync(string id)
        {
            await ValidateRequest(HttpContext.Request);
            var repo = await GetRuntimeDeviceRepositoryAsync();
            return await _deviceManager.GetDeviceByIdAsync(repo, id, OrgEntityHeader, UserEntityHeader);
        }

        [HttpGet("/api/runtime-data/device/configuration/{configurationId}")]
        public async Task<ListResponse<DeviceSummary>> GetRuntimeDevicesForConfigurationAsync(string configurationId)
        {
            await ValidateRequest(HttpContext.Request);
            var repo = await GetRuntimeDeviceRepositoryAsync();
            return await _deviceManager.GetDevicesWithConfigurationAsync(
                repo,
                configurationId,
                ListRequest.Create(1, 1000),
                OrgEntityHeader,
                UserEntityHeader);
        }

        [HttpGet("/api/runtime-data/device/group/{groupKey}")]
        public async Task<ListResponse<DeviceSummary>> GetRuntimeDevicesForGroupAsync(string groupKey)
        {
            await ValidateRequest(HttpContext.Request);
            var repo = await GetRuntimeDeviceRepositoryAsync();
            var group = await _deviceGroupManager.GetDeviceGroupByKeyAsync(
                repo,
                groupKey,
                OrgEntityHeader,
                UserEntityHeader);

            if (group == null)
            {
                return ListResponse<DeviceSummary>.FromError(
                    $"Could not find device group by key [{groupKey}].");
            }

            var summaries = group.Devices
                .Select(device => new DeviceSummary
                {
                    Id = device.Id,
                    DeviceId = device.DeviceId,
                    DeviceConfiguration = device.DeviceConfiguration?.Text,
                    DeviceConfigurationId = device.DeviceConfiguration?.Id,
                    DeviceRepo = repo.Name,
                    DeviceRepoId = repo.Id,
                    DeviceName = device.Name,
                    DeviceType = device.DeviceType?.Text,
                    DeviceTypeId = device.DeviceType?.Id
                })
                .ToList();

            return ListResponse<DeviceSummary>.Create(
                summaries,
                ListRequest.Create(1, Math.Max(1, summaries.Count)),
                false,
                null,
                null);
        }

        [HttpPut("/api/runtime-data/device")]
        public async Task<InvokeResult<Device>> UpdateRuntimeDeviceAsync([FromBody] Device device)
        {
            await ValidateRequest(HttpContext.Request);
            if (device == null)
            {
                return InvokeResult<Device>.FromError("Device body is required.");
            }

            var repo = await GetRuntimeDeviceRepositoryAsync();
            return await _deviceManager.UpdateDeviceAsync(
                repo,
                device,
                OrgEntityHeader,
                UserEntityHeader);
        }

        [HttpPost("/api/runtime-data/device/transaction")]
        public async Task<InvokeResult<decimal>> AddRuntimeDeviceTransactionAsync([FromBody] DeviceTransaction transaction)
        {
            await ValidateRequest(HttpContext.Request);

            if (transaction == null)
            {
                return InvokeResult<decimal>.FromError("Device transaction body is required.");
            }

            var settings = await _runtimeTokenManager.GetDeviceTransactionStorageAsync(
                SettingType.Instance,
                InstanceEntityHeader.Id,
                OrgEntityHeader,
                UserEntityHeader);

            if (!settings.Successful)
            {
                return InvokeResult<decimal>.FromErrors(settings.Errors.ToArray());
            }

            _deviceAccountTransactionRepo.AddSettings(settings.Result);
            return await _deviceAccountTransactionRepo.AddTransactionAsync(transaction);
        }

        [HttpPost("/api/runtime-data/log/event")]
        public async Task<InvokeResult> WriteRuntimeEventAsync([FromBody] LogRecord record)
        {
            await ValidateRequest(HttpContext.Request);
            if (record == null) return InvokeResult.FromError("Log record is required.");
            await _runtimeLogRepo.WriteAsync(OrgEntityHeader.Id, OrgEntityHeader.Text, record, false);
            return InvokeResult.Success;
        }

        [HttpPost("/api/runtime-data/log/error")]
        public async Task<InvokeResult> WriteRuntimeErrorAsync([FromBody] LogRecord record)
        {
            await ValidateRequest(HttpContext.Request);
            if (record == null) return InvokeResult.FromError("Log record is required.");
            await _runtimeLogRepo.WriteAsync(OrgEntityHeader.Id, OrgEntityHeader.Text, record, true);
            return InvokeResult.Success;
        }

        [HttpPost("/api/runtime-data/device-media/{pemId}")]
        public async Task<InvokeResult<string>> StoreRuntimeDeviceMediaAsync(string pemId, long length = 0, double? latitude = null, double? longitude = null)
        {
            await ValidateRequest(HttpContext.Request);
            var repo = await GetRuntimeDeviceRepositoryAsync();

            using var buffer = new System.IO.MemoryStream();
            await Request.Body.CopyToAsync(buffer);
            var contentType = String.IsNullOrWhiteSpace(Request.ContentType) ? "application/octet-stream" : Request.ContentType;

            return await _runtimeDeviceMediaRepo.StoreAsync(repo, OrgEntityHeader.Id, pemId, buffer.ToArray(), contentType, length, latitude, longitude);
        }

        [HttpPost("/api/runtime-data/device-media/{pemId}/attach")]
        public async Task<InvokeResult<string>> AttachRuntimeDeviceMediaAsync(string pemId, [FromBody] RuntimeDeviceMediaAttachRequest request)
        {
            await ValidateRequest(HttpContext.Request);
            if (request == null) return InvokeResult<string>.FromError("Device media attach request is required.");
            return await _runtimeDeviceMediaRepo.AttachAsync(OrgEntityHeader.Id, pemId, request.Title, request.UniqueDeviceId, request.DeviceId);
        }

        [HttpGet("/api/runtime-data/device-media/{uniqueDeviceId}/{mediaItemId}")]
        public async Task<IActionResult> GetRuntimeDeviceMediaAsync(string uniqueDeviceId, string mediaItemId)
        {
            await ValidateRequest(HttpContext.Request);
            var result = await _runtimeDeviceMediaRepo.GetAsync(OrgEntityHeader.Id, uniqueDeviceId, mediaItemId);
            if (!result.Successful || result.Result?.Data == null) return NotFound();
            return File(result.Result.Data, String.IsNullOrWhiteSpace(result.Result.ContentType) ? "application/octet-stream" : result.Result.ContentType, result.Result.FileName);
        }

        [HttpPost("/api/runtime-data/pem")]
        public async Task<InvokeResult> AddRuntimePemAsync([FromBody] object pem)
        {
            await ValidateRequest(HttpContext.Request);
            return await UpsertRuntimePemAsync(pem);
        }

        [HttpPut("/api/runtime-data/pem")]
        public async Task<InvokeResult> UpdateRuntimePemAsync([FromBody] object pem)
        {
            await ValidateRequest(HttpContext.Request);
            return await UpsertRuntimePemAsync(pem);
        }

        [HttpGet("/api/runtime-data/pem/device/{deviceId}/message/{messageId}")]
        public async Task<IActionResult> GetRuntimePemAsync(string deviceId, string messageId)
        {
            await ValidateRequest(HttpContext.Request);
            var record = await _runtimePemRepo.GetByDeviceMessageAsync(OrgEntityHeader.Id, deviceId, messageId);
            if (record == null || String.IsNullOrWhiteSpace(record.Json)) return NotFound();

            var root = JsonNode.Parse(record.Json) as JsonObject;
            if (root == null) return NotFound();

            if (!String.IsNullOrWhiteSpace(record.TextPayload))
                root["textPayload"] = record.TextPayload;

            if (!String.IsNullOrWhiteSpace(record.Device))
                root["device"] = JsonNode.Parse(record.Device);

            var envelope = root["envelope"] as JsonObject;
            if (!String.IsNullOrWhiteSpace(record.Values))
            {
                envelope ??= new JsonObject();
                envelope["values"] = JsonNode.Parse(record.Values);
                root["envelope"] = envelope;
            }

            RestoreJson(root, "outgoingMessages", record.OutgoingMessages);
            RestoreJson(root, "responseMessage", record.ResponseMessage);
            RestoreJson(root, "log", record.Log);
            RestoreJson(root, "instructions", record.Instructions);

            return Content(root.ToJsonString(), "application/json");
        }

        private async Task<InvokeResult> UpsertRuntimePemAsync(object pem)
        {
            if (pem == null)
                return InvokeResult.FromError("PEM body is required.");

            string pemJson;
            if (pem is JsonElement element)
            {
                if (element.ValueKind != JsonValueKind.Object)
                    return InvokeResult.FromError("PEM body must be a JSON object.");

                pemJson = element.GetRawText();
            }
            else if (pem is JToken token)
            {
                if (token.Type != JTokenType.Object)
                    return InvokeResult.FromError("PEM body must be a JSON object.");

                pemJson = token.ToString(Newtonsoft.Json.Formatting.None);
            }
            else
            {
                pemJson = JsonConvert.SerializeObject(pem);
            }

            var root = JsonNode.Parse(pemJson) as JsonObject;
            if (root == null) return InvokeResult.FromError("PEM body must be a JSON object.");

            var device = root["device"] as JsonObject;
            if (device != null)
            {
                device.Remove("databaseName");
                device.Remove("entityType");
                device.Remove("primaryAccessKey");
                device.Remove("secondaryAccessKey");
                device.Remove("deviceGroups");
                device.Remove("attributeMetaData");
                StripReferenceValues(device);
            }

            var envelope = root["envelope"] as JsonObject;
            if (envelope?["values"] != null)
                StripReferenceValues(envelope["values"]);

            var status = GetJsonText(root, "status");
            var errorReason = GetJsonText(root, "errorReason");
            var createdTimeStamp = GetJsonText(root, "creationTimeStamp");
            var totalProcessingMs = 0.0;
            if (DateTime.TryParse(createdTimeStamp, out var created))
                totalProcessingMs = (DateTime.UtcNow - created.ToUniversalTime()).TotalMilliseconds;

            var id = GetJsonText(root, "pemId");
            if (String.IsNullOrWhiteSpace(id)) id = Guid.NewGuid().ToString("N");

            var textPayload = GetJsonText(root, "textPayload");
            var values = envelope?["values"]?.ToJsonString();
            var outgoingMessages = root["outgoingMessages"]?.ToJsonString();
            var responseMessage = root["responseMessage"]?.ToJsonString();
            var log = root["log"]?.ToJsonString();
            var instructions = root["instructions"]?.ToJsonString();
            var deviceJson = device?.ToJsonString();

            envelope?.Remove("values");
            root.Remove("textPayload");
            root.Remove("outgoingMessages");
            root.Remove("responseMessage");
            root.Remove("log");
            root.Remove("instructions");
            root.Remove("device");

            var record = new RuntimePemStorageRecord
            {
                Id = id,
                OrganizationId = OrgEntityHeader.Id,
                DeviceId = GetJsonText(device, "deviceId") ?? "??????",
                MessageId = GetJsonText(root, "messageId"),
                Topic = GetJsonText(envelope, "topic"),
                Status = status,
                ErrorReason = errorReason,
                MessageType = GetJsonText(root, "messageType"),
                CreatedTimeStamp = createdTimeStamp,
                TotalProcessingMS = totalProcessingMs,
                Json = root.ToJsonString(),
                TextPayload = textPayload,
                Values = values,
                OutgoingMessages = outgoingMessages,
                ResponseMessage = responseMessage,
                Log = log,
                Instructions = instructions,
                Device = deviceJson,
                RuntimeVersion = GetJsonText(root, "runtimeVersion"),
                SolutionVersion = GetJsonText(root, "solutionVersion"),
                IsFailure = String.Equals(status, "Failed", StringComparison.OrdinalIgnoreCase) ||
                    (!String.IsNullOrWhiteSpace(errorReason) && !String.Equals(errorReason, "None", StringComparison.OrdinalIgnoreCase))
            };

            await _runtimePemRepo.UpsertAsync(record);
            return InvokeResult.Success;
        }

        private static void RestoreJson(JsonObject root, string propertyName, string json)
        {
            if (!String.IsNullOrWhiteSpace(json))
                root[propertyName] = JsonNode.Parse(json);
        }

        private static void StripReferenceValues(JsonNode node)
        {
            if (node is JsonObject obj)
            {
                foreach (var property in obj.ToList())
                {
                    if ((String.Equals(property.Key, "stateSet", StringComparison.OrdinalIgnoreCase) ||
                         String.Equals(property.Key, "unitSet", StringComparison.OrdinalIgnoreCase)) &&
                        property.Value is JsonObject reference)
                    {
                        reference.Remove("value");
                    }

                    if (property.Value != null)
                        StripReferenceValues(property.Value);
                }
            }
            else if (node is JsonArray array)
            {
                foreach (var child in array)
                    if (child != null) StripReferenceValues(child);
            }
        }

        private static string GetJsonText(JsonObject value, string propertyName)
        {
            if (value == null || !value.TryGetPropertyValue(propertyName, out var node) || node == null) return null;
            try { return node.GetValue<string>(); }
            catch { return node.ToJsonString().Trim('"'); }
        }

        [HttpPost("/api/runtime-data/device/archive")]
        public async Task<InvokeResult> AddRuntimeDeviceArchiveAsync([FromBody] DeviceArchive archive)
        {
            await ValidateRequest(HttpContext.Request);
            if (archive == null) return InvokeResult.FromError("Device archive body is required.");
            var repo = await GetRuntimeDeviceRepositoryAsync();
            await _deviceArchiveRepo.AddArchiveAsync(repo, archive);
            return InvokeResult.Success;
        }

        [HttpPost("/api/runtime-data/device/sensor-archive")]
        public async Task<InvokeResult> AddRuntimeSensorArchiveAsync([FromBody] SensorDataArchive archive)
        {
            await ValidateRequest(HttpContext.Request);
            if (archive == null) return InvokeResult.FromError("Sensor archive body is required.");
            var repo = await GetRuntimeDeviceRepositoryAsync();
            await _sensorDataArchiveRepo.AddSensorDataArchiveAsync(repo, archive);
            return InvokeResult.Success;
        }

        [HttpPost("/api/runtime-data/device/exception")]
        public async Task<InvokeResult> AddRuntimeDeviceExceptionAsync([FromBody] DeviceException exception)
        {
            await ValidateRequest(HttpContext.Request);
            if (exception == null) return InvokeResult.FromError("Device exception body is required.");
            var repo = await GetRuntimeDeviceRepositoryAsync();
            await _deviceExceptionRepo.AddDeviceExceptionAsync(repo, exception);
            return InvokeResult.Success;
        }

        [HttpGet("/api/runtime-data/device/status/current/{deviceUniqueId}")]
        public async Task<InvokeResult<DeviceStatus>> GetRuntimeCurrentDeviceStatusAsync(string deviceUniqueId)
        {
            await ValidateRequest(HttpContext.Request);
            var repo = await GetRuntimeDeviceRepositoryAsync();
            var status = await _deviceStatusChangeRepo.GetDeviceStatusAsync(repo, deviceUniqueId);
            return InvokeResult<DeviceStatus>.Create(status);
        }

        [HttpGet("/api/runtime-data/device/status/history/{deviceId}")]
        public async Task<ListResponse<DeviceStatus>> GetRuntimeDeviceStatusHistoryAsync(string deviceId)
        {
            await ValidateRequest(HttpContext.Request);
            var repo = await GetRuntimeDeviceRepositoryAsync();
            return await _deviceStatusChangeRepo.GetDeviceStatusHistoryAsync(repo, deviceId, ListRequest.Create(1, 1000));
        }

        [HttpGet("/api/runtime-data/device/status/current")]
        public async Task<ListResponse<DeviceStatus>> GetRuntimeCurrentDeviceStatusesAsync()
        {
            await ValidateRequest(HttpContext.Request);
            var repo = await GetRuntimeDeviceRepositoryAsync();
            return await _deviceStatusChangeRepo.GetWatchdogDeviceStatusAsync(repo, ListRequest.Create(1, 1000));
        }

        [HttpPost("/api/runtime-data/device/status/current")]
        public async Task<InvokeResult> AddRuntimeCurrentDeviceStatusAsync([FromBody] DeviceStatus status)
        {
            await ValidateRequest(HttpContext.Request);
            if (status == null) return InvokeResult.FromError("Device status body is required.");
            var repo = await GetRuntimeDeviceRepositoryAsync();
            await _deviceStatusChangeRepo.AddDeviceStatusAsync(repo, status);
            return InvokeResult.Success;
        }

        [HttpPut("/api/runtime-data/device/status/current")]
        public async Task<InvokeResult> UpdateRuntimeCurrentDeviceStatusAsync([FromBody] DeviceStatus status)
        {
            await ValidateRequest(HttpContext.Request);
            if (status == null) return InvokeResult.FromError("Device status body is required.");
            var repo = await GetRuntimeDeviceRepositoryAsync();
            await _deviceStatusChangeRepo.UpdateDeviceStatusAsync(repo, status);
            return InvokeResult.Success;
        }

        [HttpPost("/api/runtime-data/device/status/history")]
        public async Task<InvokeResult> AddRuntimeDeviceStatusHistoryAsync([FromBody] DeviceStatus status)
        {
            await ValidateRequest(HttpContext.Request);
            if (status == null) return InvokeResult.FromError("Device status body is required.");
            var repo = await GetRuntimeDeviceRepositoryAsync();
            await _deviceStatusChangeRepo.AddDeviceStatusHistoryAsync(repo, status);
            return InvokeResult.Success;
        }

        [HttpPost("/api/runtime-data/device/connection-event")]
        public async Task<InvokeResult> AddRuntimeDeviceConnectionEventAsync([FromBody] DeviceConnectionEvent connectionEvent)
        {
            await ValidateRequest(HttpContext.Request);

            if (connectionEvent == null)
            {
                return InvokeResult.FromError("Device connection event body is required.");
            }

            if (String.IsNullOrWhiteSpace(connectionEvent.DeviceId))
            {
                return InvokeResult.FromError("Device connection event DeviceId is required.");
            }

            var repo = await GetRuntimeDeviceRepositoryAsync();
            return await _deviceConnectionEventRepo.AddDeviceConnectionEventAsync(repo, connectionEvent);
        }

        [HttpPost("/api/runtime-data/device/proximity")]
        public async Task<InvokeResult> WriteDeviceProximityObservationsAsync([FromBody] List<DeviceProximityObservation> observations)
        {
            // Runtime-signed request verification is mandatory before accepting a batch.
            await ValidateRequest(HttpContext.Request);
            if (observations == null || observations.Count == 0 || observations.Count > 100)
                return InvokeResult.FromError("A batch must contain between 1 and 100 proximity observations.");

            var repo = await GetRuntimeDeviceRepositoryAsync();
            var now = DateTime.UtcNow;
            foreach (var item in observations)
            {
                if (item == null || String.IsNullOrWhiteSpace(item.DeviceUniqueId) ||
                    String.IsNullOrWhiteSpace(item.ObservedDeviceId) ||
                    item.TimeStamp == default(DateTime) ||
                    item.TimeStamp > now.AddMinutes(5) || item.TimeStamp < now.AddDays(-14) ||
                    !String.Equals(item.DeviceRepoId, repo.Id, StringComparison.OrdinalIgnoreCase))
                    return InvokeResult.FromError("Proximity batch contains invalid identity or timestamp.");

                // Always use the organization established by validated runtime signature,
                // never organization information from a posted JSON body.
                item.OrganizationId = OrgEntityHeader.Id;
                item.Organization = OrgEntityHeader.Text;
            }
            await _deviceProximityObservationRepo.WriteAsync(observations);
            return InvokeResult.Success;
        }

        [HttpPost("/api/runtime-data/notification/{target}")]
        public async Task<InvokeResult> PublishRuntimeNotificationAsync(Targets target, [FromBody] Notification notification)
        {
            await ValidateRequest(HttpContext.Request);

            if (notification == null)
            {
                return InvokeResult.FromError("Notification body is required.");
            }

            await _runtimeNotificationPublisher.PublishAsync(target, notification);
            return InvokeResult.Success;
        }

        private static readonly JsonSerializerSettings _jsonSettings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.Auto,
            Formatting = Newtonsoft.Json.Formatting.None,
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
        };

        /// <summary>
        /// Deployment Instance - Get Full
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/full")]
        public async Task<string> GetFullInstanceAsync()
        {
            try
            {
                await ValidateRequest(HttpContext.Request);
                var deviceInstanceResponse = await _instanceManager.LoadFullInstanceAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
                return JsonConvert.SerializeObject(deviceInstanceResponse, _jsonSettings);
            }
            catch (Exception ex)
            {
                _logger.AddException(this.Tag(), ex, InstanceEntityHeader.Id.ToKVP("instanceId"));
                throw;
            }
         }

        /// <summary>
        /// Runtime Controller - Request Connection for device watchdog timer
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/devicewatchdog/settings")]
        public async Task<InvokeResult<ConnectionSettings>> GetDeviceWatchdogConnectionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetDeviceWatchdogConnectionAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Request Connection for device event connection storage
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/deviceconnectionevent/settings")]
        public async Task<InvokeResult<ConnectionSettings>> GetDeviceEventConnectionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetDeviceEventConnectionAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Request Connection for Usage Storage Storage
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/usage/settings")]
        public async Task<InvokeResult<ConnectionSettings>> GetUsageStorageConnectionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetUsageStorageConnectionAsync(SettingType.Instance, InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// RuntimeData - persist a natural runtime usage metrics cohort.
        /// </summary>
        [HttpPost("/api/runtime-data/usage")]
        public async Task<InvokeResult> AddUsageMetricsAsync([FromBody] UsageMetricsBatchRequest request)
        {
            await ValidateRequest(HttpContext.Request);

            if (request == null || request.Metrics == null)
            {
                return InvokeResult.FromError("Usage metrics batch is required.");
            }

            return await _usageMetricsManager.AddMetricsAsync(
                request.Metrics,
                InstanceEntityHeader.Id,
                OrgEntityHeader,
                UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Request Connection for Usage Storage Storage
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/device/transactionstorage")]
        public async Task<InvokeResult<ConnectionSettings>> GetDeviceTransactionStorageAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetDeviceTransactionStorageAsync(SettingType.Instance, InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Request Connection for Web Socket Notify Connection
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/wsnotify/rabbitmq/settings")]
        public async Task<InvokeResult<ConnectionSettings>> GetRabbitMQNotifyConnectionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetRabbitMQWSNotifyConnectionAsync(SettingType.Instance, InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Request Connection for RPC Service Bus Connection
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/rpc/settings")]
        public async Task<InvokeResult<RPCSettings>> GetRPCConnectionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetRPCConnectionAsync(SettingType.Instance, InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Get Storage Settings for EH Check Point
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/ehcheckpoint/settings")]
        public async Task<InvokeResult<ConnectionSettings>> GetEHCheckPointSettingsAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetEHCheckPointStorageSttings(SettingType.Instance, InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Get User by User Id, user must belong to the org that has the deployment that is requesting the data, no sensitive data will be sent.
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("/api/deployment/usernotifinfo/{id}")]
        public async Task<InvokeResult<UserNotificationInfo>> GetUserAsync(string id)
        {
            await ValidateRequest(HttpContext.Request);

            if (await _orgUserRepo.QueryOrgHasUserAsync(OrgEntityHeader.Id, id))
            {
                var user = await _userManager.GetUserByIdAsync(id, OrgEntityHeader, UserEntityHeader);
                if(user == null)
                {
                    return InvokeResult<UserNotificationInfo>.FromError("Could not find requested user by user id");
                }
                else
                {
                    return InvokeResult<UserNotificationInfo>.Create(new UserNotificationInfo()
                    {
                        Id = id,
                        Email = user.Email.ToLower(),
                        Phone = user.PhoneNumber
                    });
                }
            }
            else
            {
                return InvokeResult<UserNotificationInfo>.FromError("Requested user does not belong to deployment org");
            }
        }

        private async Task<InvokeResult> SendToUserAsync(UserMessage message)
        {
            if (!String.IsNullOrEmpty(message.UserId))
            {
                var getUserResult = await GetUserAsync(message.UserId);
                if (!getUserResult.Successful)
                {
                    throw new InvalidDataException("RuntimeController_SendUserMessageAsync", getUserResult.Errors.Select(er => er.Message).ToArray());
                }

                if (String.IsNullOrEmpty(message.Phone))
                {
                    message.Phone = getUserResult.Result.Phone;
                }

                if (String.IsNullOrEmpty(message.Email))
                {
                    message.Email = getUserResult.Result.Email;
                }
            }

            if (String.IsNullOrEmpty(message.Phone) && (message.MessageType == MessageTypes.SMS || message.MessageType == MessageTypes.SMSAndEmail))
            {
                if (String.IsNullOrEmpty(message.UserId))
                    throw new InvalidDataException(errors: new string[] { "Did not supply User Id to load user, and phone number was not provided." });
                else
                    throw new InvalidDataException(errors: new string[] { $"User with id: {message.UserId} does not have a phone number." });
            }

            if (String.IsNullOrEmpty(message.Email) && (message.MessageType == MessageTypes.Email || message.MessageType == MessageTypes.SMSAndEmail))
            {
                if (String.IsNullOrEmpty(message.UserId))
                    throw new InvalidDataException(errors: new string[] { "Did not supply User Id to load user, and email  was not provided." });
                else
                    throw new InvalidDataException(errors: new string[] { $"User with id: {message.UserId} does not have a valid email address." });
            }

            switch (message.MessageType)
            {
                case MessageTypes.Email:
                    if (String.IsNullOrEmpty(message.Body) || String.IsNullOrEmpty(message.Subject))
                    {
                        throw new InvalidDataException(errors: new string[] { "Body and Subject are required to send an email." });
                    }

                    await _emailSender.SendAsync(message.Email, message.Subject, message.Body, OrgEntityHeader, UserEntityHeader);
                    break;
                case MessageTypes.SMS:
                    if (String.IsNullOrEmpty(message.Body))
                    {
                        throw new InvalidDataException(errors: new string[] { "Body is required to send an SMS Message." });
                    }

                    await _smsSender.SendAsync(message.Phone, message.Body);

                    break;
                case MessageTypes.SMSAndEmail:
                    if (String.IsNullOrEmpty(message.Body) || String.IsNullOrEmpty(message.Subject))
                    {
                        throw new InvalidDataException(errors: new string[] { "Body and Subject are required." });
                    }

                    await _smsSender.SendAsync(message.Phone, message.Body);
                    await _emailSender.SendAsync(message.Email, message.Subject, message.Body, OrgEntityHeader, UserEntityHeader);
                    break;
            }

            return InvokeResult.Success;
        }

        [HttpPost("/api/deployment/user/message")]
        public async Task<InvokeResult> SendUserNotificationAsync([FromBody] UserMessage message)
        {
            await ValidateRequest(HttpContext.Request);


            if(!String.IsNullOrEmpty(message.UserId))
            {
                var sendResult = await SendToUserAsync(message);
                if (!sendResult.Successful) return sendResult;
            }
            
            if (!String.IsNullOrEmpty(message.DistributionGroupId))
            {
                var group = await _distroManager.GetListAsync(message.DistributionGroupId, OrgEntityHeader, UserEntityHeader);
                if (group == null) return InvokeResult.FromError($"Could not load distribution group for group id [{message.DistributionGroupId}].");

                foreach (var user in group.AppUsers)
                {
                    message.UserId = user.Id;
                    // before calling the method to send an email to a user
                    // clear the phone/email on th emessage this will allow
                    // the email message to send to the user id, not just the 
                    // email on the message
                    message.Phone = null;
                    message.Email = null;
                    var sendResult = await SendToUserAsync(message);
                    if (!sendResult.Successful) return sendResult;
                }
            }
            
            if(!String.IsNullOrEmpty(message.Phone))
            {
                var sendResult = await _smsSender.SendAsync(message.Phone, message.Body);
                if (!sendResult.Successful) return sendResult;
            }

            if(!String.IsNullOrEmpty(message.Email))
            {
                var sendResult = await _emailSender.SendAsync(message.Email, message.Subject, message.Body, OrgEntityHeader, UserEntityHeader);
                if (!sendResult.Successful) return sendResult;
            }

            return InvokeResult.Success;
        }

        /// <summary>
        /// Runtime Controller - Create a Service Ticket
        /// </summary>
        /// <param name="templateid">Template Id of Ticket to Create</param>
        /// <param name="repoid">Device Repository for the device that the ticket will be creatd for.</param>
        /// <param name="deviceid">Device Id (32 byte unique id) of the device for the ticket </param>
        /// <returns></returns>
        [HttpGet("/api/deployment/fslite/ticket/{templateid}/{repoid}/{deviceid}")]
        public Task<InvokeResult<string>> CreateTicket(string templateid, string repoid, string deviceid)
        {
            return _ticketCreator.CreateServiceTicketAsync(templateid, repoid, deviceid, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Create a Service Ticket
        /// </summary>
        /// <returns></returns>
        [HttpPost("/api/deployment/fslite/ticket")]
        public Task<InvokeResult<string>> CreateTicketAsync([FromBody] CreateServiceTicketRequest request)
        {
            return _ticketCreator.CreateServiceTicketAsync(request,  OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Get PEM Storage Connection 
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/pem/settings")]
        public async Task<InvokeResult<ConnectionSettings>> GetPEMStorageConnectionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetPEMStorageSettingsAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Get Device Data Settings
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/devicedata/settings")]
        public async Task<InvokeResult<DeviceDataStorageSettings>> GetDeviceArchiveStorageConnectionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetDataStorageSettingsAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Get Device Sensor Data Archives
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/sensorarchivedata/settings")]
        public async Task<InvokeResult<ConnectionSettings>> GetSensorDataArchiveStorageConnectionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetSensorDataArchiveSettingsAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }


        /// <summary>
        /// Runtime Controller - Get Logging Settings
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/logging/settings")]
        public async Task<InvokeResult<LoggingSettings>> GetLoggingSettings()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetLoggingSettingsAsync(SettingType.Instance, InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Download a specific model revision
        /// </summary>
        /// <param name="modelid"></param>
        /// <param name="revisionid"></param>
        /// <returns></returns>
        [HttpGet("/api/deployment/ml/model/{modelid}/{revisionid}")]
        public async Task<IActionResult> GetMLModelAsync(string modelid, string revisionid)
        {
            await ValidateRequest(HttpContext.Request);

            var model = await _modelManager.GetModelAsync(modelid, OrgEntityHeader, UserEntityHeader);

            var modelRevision = model.Revisions.First(md => md.Id == revisionid);

            var result = await _modelManager.GetMLModelAsync(modelid, modelRevision.VersionNumber, OrgEntityHeader, UserEntityHeader);

            if (!result.Successful)
            {
                throw new Exception(result.Errors.First().Message);
            }

            var ms = new System.IO.MemoryStream(result.Result);
            return new FileStreamResult(ms, "application/octet-stream")
            {
                FileDownloadName = modelRevision.FileName
            };
        }

        /// <summary>
        /// Download a specific model revision
        /// </summary>
        /// <param name="modelid"></param>
        /// <returns></returns>
        [HttpGet("/api/deployment/ml/model/{modelid}")]
        public async Task<IActionResult> GetDefaultMLModelAsync(string modelid)
        {
            await ValidateRequest(HttpContext.Request);
            var model = await _modelManager.GetModelAsync(modelid, OrgEntityHeader, UserEntityHeader);
            var modelRevision = model.Revisions.FirstOrDefault(md => md.Id == model.PreferredRevision.Id);
            if(modelRevision == null)
            {
                return new NotFoundResult();
            }

            return await GetMLModelAsync(modelid, modelRevision.Id);
        }

        /// <summary>
        /// Runtime Controller - Get Cache Settings
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/cache/settings")]
        public async Task<InvokeResult<ConnectionSettings>> GetCacheSettings()
        {
            await ValidateRequest(HttpContext.Request);
            return await _runtimeTokenManager.GetNuvIoTCacheSettingsAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - Get Instance Solution Versionn 
        /// </summary>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/solutionversion")]
        public async Task<InvokeResult<string>> GetSolutionVersionAsync()
        {
            await ValidateRequest(HttpContext.Request);
            var instance = await _instanceManager.GetInstanceAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
            if (EntityHeader.IsNullOrEmpty(instance.Result.Version))
            {
                return InvokeResult<string>.Create("latest");
            }
            else
            {
                return InvokeResult<string>.Create(instance.Result.Version.Id);
            }
        }

        /// <summary>
        /// Runtime Controller - Get Instance Solution Versionn 
        /// </summary>
        /// <param name="hostid">ID Of the Host </param>
        /// <param name="status">true/false</param>
        /// <param name="version">Current version of runtime.</param>
        /// <returns></returns>
        [HttpGet("/api/deployment/host/{hostid}/{status}/{version}")]
        public async Task<InvokeResult> UpdateHostStatusAsync(string hostid, string status, string version)
        {
            if (String.IsNullOrEmpty(hostid)) return InvokeResult.FromError("host id is a required field.");

            await ValidateRequest(HttpContext.Request);
            var instance = await _instanceManager.GetInstanceAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);

            if (Enum.TryParse<HostStatus>(status, out HostStatus hostStatus))
            {
                return await _hostManager.UpdateDeploymentHostStatusAsync(hostid, hostStatus, version, OrgEntityHeader, UserEntityHeader);
            }
            else
            {
                return InvokeResult.FromError($"Could not parse [status] to DeploymentInstanceStates");
            }
        }

        /// <summary>
        /// Runtime Controller - pdate Status Async
        /// </summary>
        /// <param name="status">New Stauts must be one of DeploymentInstanceStates </param>
        /// <param name="isdeployed">true/false</param>
        /// <param name="version">Current version of runtime.</param>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/status/{status}/{isdeployed}/{version}")]
        public async Task<InvokeResult> UpdateInstanceStatusAsync(String status, bool isdeployed, string version)
        {
            await ValidateRequest(HttpContext.Request);
            if (Enum.TryParse<DeploymentInstanceStates>(status, out DeploymentInstanceStates newStatus))
            {
                var result = await _instanceManager.UpdateInstanceStatusAsync(InstanceEntityHeader.Id, newStatus, isdeployed, version, OrgEntityHeader, UserEntityHeader);
                if (!result.Successful) return result;


                if (newStatus == DeploymentInstanceStates.Starting || newStatus == DeploymentInstanceStates.Pausing || newStatus == DeploymentInstanceStates.Stopping)
                {
                    var instance = await _instanceManager.GetInstanceAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
                    foreach (var host in instance.Result.ServiceHosts)
                    {
                        switch(newStatus)
                        {
                            case DeploymentInstanceStates.Starting:
                                return await _remoteServiceManager.RemoteInstanceStartingAsync(host.OwnerOrg.Id, host.HostId, InstanceEntityHeader.Id);
                            case DeploymentInstanceStates.Pausing:
                                return await _remoteServiceManager.RemoteInstancePausingAsync(host.OwnerOrg.Id, host.HostId, InstanceEntityHeader.Id);
                            case DeploymentInstanceStates.Stopping:
                                return await _remoteServiceManager.RemoteInstanceStoppingAsync(host.OwnerOrg.Id, host.HostId, InstanceEntityHeader.Id);
                        }

                    }
                }

                return InvokeResult.Success;
            }
            else
            {
                return InvokeResult.FromError($"Could not parse [status] to DeploymentInstanceStates");
            }
        }

        /// <summary>
        /// Handle a device exception. (keep for legacy, should have two ee's as in Handle Exception not Handle xception
        /// </summary>
        /// <returns></returns>
        [HttpPost("/api/device/handlexception")]
        public async Task<InvokeResult> HandleDeviceExcptionAsync([FromBody] DeviceException deviceExcpetion)
        {
            await ValidateRequest(HttpContext.Request);
            return await _deviceErrorHandler.HandleDeviceExceptionAsync(deviceExcpetion, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Handle a device exception.
        /// </summary>
        /// <returns></returns>
        [HttpPost("/api/device/handleexception")]
        public async Task<InvokeResult> HandleDeviceExcptionExAsync([FromBody] DeviceException deviceExcpetion)
        {
            await ValidateRequest(HttpContext.Request);
            return await _deviceErrorHandler.HandleDeviceExceptionAsync(deviceExcpetion, OrgEntityHeader, UserEntityHeader);
        }


        /// <summary>
        /// Raise a notification for the device and notification key.
        /// </summary>
        /// <param name="raisedNotification"></param>
        /// <returns></returns>
        [HttpPost("/api/device/notification/generate")]
        public async Task<InvokeResult<string>> GenerateNotification([FromBody] RaisedDeviceNotification raisedNotification)
        {
            await ValidateRequest(HttpContext.Request);

            return await _notificationSender.RaiseNotificationAsync(raisedNotification, OrgEntityHeader, UserEntityHeader);
        }

        [HttpPost("/api/device/status/online")]
        public async Task<InvokeResult<Device>> DeviceOnlineAsync([FromBody] Device device, string lastContact)
        {
            await ValidateRequest(HttpContext.Request);

            if (!device.DisableWatchdog)
                await _notificationSender.SendDeviceOnlineNotificationAsync(device, lastContact, false, OrgEntityHeader, UserEntityHeader);

            return await _deviceManager.HandleDeviceOnlineAsync(device, OrgEntityHeader, UserEntityHeader);
        }

        [HttpPost("/api/device/status/offline")]
        public async Task<InvokeResult<Device>> DeviceOfflineAsync([FromBody] Device device, string lastcontact)
        {
            await ValidateRequest(HttpContext.Request);

            if(!device.DisableWatchdog)
                await _notificationSender.SendDeviceOfflineNotificationAsync(device, lastcontact, false, OrgEntityHeader, UserEntityHeader);

            return await _deviceManager.HandleDeviceOfflineAsync(device, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Clear a device exception.
        /// </summary>
        /// <returns></returns>
        [HttpPost("/api/device/clearexception")]
        public async Task<InvokeResult> ClearDeviceExcptionAsync([FromBody] DeviceException deviceExcpetion)
        {
            await ValidateRequest(HttpContext.Request);

            return await _deviceErrorHandler.ClearDeviceExceptionAsync(deviceExcpetion, OrgEntityHeader, UserEntityHeader);
        }

        /// <summary>
        /// Runtime Controller - allocate a service intance resource.
        /// </summary>
        /// <param name="type">Type of resource to allocate.</param>
        /// <param name="replaceExisting">If existing one is there should it be replaced</param>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/instanceservice/allocate/{type}")]
        public async Task<InvokeResult<InstanceService>> AllocateInstanceServiceAsync (string type, bool replaceExisting = false)
        {
            await ValidateRequest(HttpContext.Request);
            if (Enum.TryParse<HostTypes>(type, out HostTypes hostType))
            {
                return await _instanceManager.AllocateInstanceServiceAsync(InstanceEntityHeader.Id, hostType, replaceExisting, OrgEntityHeader, UserEntityHeader);
            }
            else
            {
                return InvokeResult<InstanceService>.FromError($"Could not parse {type} to HostTypes");
            }
        }

        /// <summary>
        /// Runtime Controller - deallocate a service instance resource.
        /// </summary>
        /// <param name="id">ID of instance account to remove.</param>
        /// <returns></returns>
        [HttpDelete("/api/deployment/instance/instanceservice/{id}")]
        public async Task<InvokeResult> RemoveInstanceServiceAsync(string id)
        {
            await ValidateRequest(HttpContext.Request);
            
           return await _instanceManager.RemoveInstanceAccountAsync(InstanceEntityHeader.Id, id, OrgEntityHeader, UserEntityHeader);            
        }
        
        /// <summary>
        /// Runtime Controller - Get service accounts.
        /// </summary>
        /// <returns></returns>
        [HttpDelete("/api/deployment/instance/accounts")]
        public async Task<ListResponse<InstanceAccount>> GetInstanceAccounts()
        {
            await ValidateRequest(HttpContext.Request);
            var accounts = await _instanceManager.GetInstanceAccountsAsync(InstanceEntityHeader.Id, OrgEntityHeader, UserEntityHeader);
            return ListResponse<InstanceAccount>.Create(accounts);
        }

        /// <summary>
        /// Media Resource - Download a media resource file.
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("/api/deployment/instance/mediaa/{id}/download")]
        public async Task<IActionResult> DownloadMedia(string id)
        {
            await ValidateRequest(HttpContext.Request);

            var response = await _mediaServicesManager.GetResourceMediaAsync(id, OrgEntityHeader, UserEntityHeader);
            var ms = new System.IO.MemoryStream(response.ImageBytes);
            return File(ms, response.ContentType, response.FileName);
        }
    }
}
