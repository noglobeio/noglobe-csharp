// Written by clients/generate.mjs from docs/api/openapi.json.
#nullable enable
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Noglobe;

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record Session
{
    /// <summary>One of ok, mfa_required, mfa_enrollment_required.</summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>User.</summary>
    [JsonPropertyName("user")]
    public required string User { get; init; }

    /// <summary>Csrf token.</summary>
    [JsonPropertyName("csrf_token")]
    public required string CsrfToken { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record SessionInfo
{
    /// <summary>User.</summary>
    [JsonPropertyName("user")]
    public required string User { get; init; }

    /// <summary>Is root.</summary>
    [JsonPropertyName("is_root")]
    public required bool IsRoot { get; init; }

    /// <summary>Actions on users and the deployment, such as iam:CreateUser, that work on at least one resource. Empty until the second factor is done.</summary>
    [JsonPropertyName("permissions")]
    public required IReadOnlyList<string> Permissions { get; init; }

    /// <summary>One of ok, mfa_required, mfa_enrollment_required.</summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>Mfa enrolled.</summary>
    [JsonPropertyName("mfa_enrolled")]
    public required bool MfaEnrolled { get; init; }

    /// <summary>Has password.</summary>
    [JsonPropertyName("has_password")]
    public required bool HasPassword { get; init; }

    /// <summary>Csrf token.</summary>
    [JsonPropertyName("csrf_token")]
    public required string CsrfToken { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("expires_at_unix")]
    public required long ExpiresAtUnix { get; init; }

    /// <summary>Idle timeout secs.</summary>
    [JsonPropertyName("idle_timeout_secs")]
    public required long IdleTimeoutSecs { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record AccessKey
{
    /// <summary>Access key id.</summary>
    [JsonPropertyName("access_key_id")]
    public required string AccessKeyId { get; init; }

    /// <summary>Owner.</summary>
    [JsonPropertyName("owner")]
    public required string Owner { get; init; }

    /// <summary>One of active, inactive.</summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("created_at")]
    public required long CreatedAt { get; init; }

    /// <summary>Expires at.</summary>
    [JsonPropertyName("expires_at")]
    public long? ExpiresAt { get; init; }

    /// <summary>Service account.</summary>
    [JsonPropertyName("service_account")]
    public required bool ServiceAccount { get; init; }

    /// <summary>Description.</summary>
    [JsonPropertyName("description")]
    public required string Description { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record NewAccessKey
{
    /// <summary>Access key id.</summary>
    [JsonPropertyName("access_key_id")]
    public required string AccessKeyId { get; init; }

    /// <summary>Owner.</summary>
    [JsonPropertyName("owner")]
    public required string Owner { get; init; }

    /// <summary>One of active, inactive.</summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("created_at")]
    public required long CreatedAt { get; init; }

    /// <summary>Expires at.</summary>
    [JsonPropertyName("expires_at")]
    public long? ExpiresAt { get; init; }

    /// <summary>Service account.</summary>
    [JsonPropertyName("service_account")]
    public required bool ServiceAccount { get; init; }

    /// <summary>Description.</summary>
    [JsonPropertyName("description")]
    public required string Description { get; init; }

    /// <summary>Returned only here.</summary>
    [JsonPropertyName("secret_key")]
    public required string SecretKey { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record User
{
    /// <summary>Name.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Is root.</summary>
    [JsonPropertyName("is_root")]
    public required bool IsRoot { get; init; }

    /// <summary>One of active, disabled.</summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("created_at")]
    public required long CreatedAt { get; init; }

    /// <summary>Mfa enabled.</summary>
    [JsonPropertyName("mfa_enabled")]
    public required bool MfaEnabled { get; init; }

    /// <summary>Groups.</summary>
    [JsonPropertyName("groups")]
    public required IReadOnlyList<string> Groups { get; init; }

    /// <summary>Policies.</summary>
    [JsonPropertyName("policies")]
    public required IReadOnlyList<string> Policies { get; init; }

    /// <summary>Locked.</summary>
    [JsonPropertyName("locked")]
    public required bool Locked { get; init; }

    /// <summary>Password set.</summary>
    [JsonPropertyName("password_set")]
    public required bool PasswordSet { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record UserDetail
{
    /// <summary>Name.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Is root.</summary>
    [JsonPropertyName("is_root")]
    public required bool IsRoot { get; init; }

    /// <summary>One of active, disabled.</summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("created_at")]
    public required long CreatedAt { get; init; }

    /// <summary>Mfa enabled.</summary>
    [JsonPropertyName("mfa_enabled")]
    public required bool MfaEnabled { get; init; }

    /// <summary>Groups.</summary>
    [JsonPropertyName("groups")]
    public required IReadOnlyList<string> Groups { get; init; }

    /// <summary>Policies.</summary>
    [JsonPropertyName("policies")]
    public required IReadOnlyList<string> Policies { get; init; }

    /// <summary>Locked.</summary>
    [JsonPropertyName("locked")]
    public required bool Locked { get; init; }

    /// <summary>Password set.</summary>
    [JsonPropertyName("password_set")]
    public required bool PasswordSet { get; init; }

    /// <summary>Is self.</summary>
    [JsonPropertyName("is_self")]
    public required bool IsSelf { get; init; }

    /// <summary>False if this user has administrative rights that the caller lacks.</summary>
    [JsonPropertyName("can_manage")]
    public required bool CanManage { get; init; }

    /// <summary>Session count.</summary>
    [JsonPropertyName("session_count")]
    public required long SessionCount { get; init; }

    /// <summary>Access keys.</summary>
    [JsonPropertyName("access_keys")]
    public required IReadOnlyList<AccessKey> AccessKeys { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record Group
{
    /// <summary>Name.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("created_at")]
    public required long CreatedAt { get; init; }

    /// <summary>Members.</summary>
    [JsonPropertyName("members")]
    public required IReadOnlyList<string> Members { get; init; }

    /// <summary>Policies.</summary>
    [JsonPropertyName("policies")]
    public required IReadOnlyList<string> Policies { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record Bucket
{
    /// <summary>Name.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("created_at")]
    public required long CreatedAt { get; init; }

    /// <summary>Objects.</summary>
    [JsonPropertyName("objects")]
    public required long Objects { get; init; }

    /// <summary>Bytes.</summary>
    [JsonPropertyName("bytes")]
    public required long Bytes { get; init; }

    /// <summary>Has policy.</summary>
    [JsonPropertyName("has_policy")]
    public required bool HasPolicy { get; init; }

    /// <summary>Readable without an account: everything, or something in it. One of all, some, .</summary>
    [JsonPropertyName("public")]
    public string? Public { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record Link
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>Key.</summary>
    [JsonPropertyName("key")]
    public required string Key { get; init; }

    /// <summary>By.</summary>
    [JsonPropertyName("by")]
    public required string By { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("created_at")]
    public required long CreatedAt { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("expires_at")]
    public required long ExpiresAt { get; init; }

    /// <summary>Download.</summary>
    [JsonPropertyName("download")]
    public required bool Download { get; init; }

    /// <summary>Path and query of the link, for its creator and root.</summary>
    [JsonPropertyName("address")]
    public string? Address { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record LifecycleRule
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>Enabled.</summary>
    [JsonPropertyName("enabled")]
    public required bool Enabled { get; init; }

    /// <summary>Prefix.</summary>
    [JsonPropertyName("prefix")]
    public required string Prefix { get; init; }

    /// <summary>Larger than.</summary>
    [JsonPropertyName("larger_than")]
    public long? LargerThan { get; init; }

    /// <summary>Smaller than.</summary>
    [JsonPropertyName("smaller_than")]
    public long? SmallerThan { get; init; }

    /// <summary>Expire days.</summary>
    [JsonPropertyName("expire_days")]
    public long? ExpireDays { get; init; }

    /// <summary>Unix seconds, midnight UTC.</summary>
    [JsonPropertyName("expire_date")]
    public long? ExpireDate { get; init; }

    /// <summary>Expire markers.</summary>
    [JsonPropertyName("expire_markers")]
    public bool? ExpireMarkers { get; init; }

    /// <summary>Noncurrent days.</summary>
    [JsonPropertyName("noncurrent_days")]
    public long? NoncurrentDays { get; init; }

    /// <summary>Noncurrent keep.</summary>
    [JsonPropertyName("noncurrent_keep")]
    public long? NoncurrentKeep { get; init; }

    /// <summary>Abort days.</summary>
    [JsonPropertyName("abort_days")]
    public long? AbortDays { get; init; }

    /// <summary>Only objects with all of these tags.</summary>
    [JsonPropertyName("tags")]
    public IReadOnlyDictionary<string, string>? Tags { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record CorsRule
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>Origins.</summary>
    [JsonPropertyName("origins")]
    public required IReadOnlyList<string> Origins { get; init; }

    /// <summary>Methods.</summary>
    [JsonPropertyName("methods")]
    public required IReadOnlyList<string> Methods { get; init; }

    /// <summary>Headers.</summary>
    [JsonPropertyName("headers")]
    public IReadOnlyList<string>? Headers { get; init; }

    /// <summary>Expose.</summary>
    [JsonPropertyName("expose")]
    public IReadOnlyList<string>? Expose { get; init; }

    /// <summary>Seconds.</summary>
    [JsonPropertyName("max_age")]
    public long? MaxAge { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record Queue
{
    /// <summary>Events that are not sent yet.</summary>
    [JsonPropertyName("waiting")]
    public required long Waiting { get; init; }

    /// <summary>Events dropped because too many were waiting.</summary>
    [JsonPropertyName("lost")]
    public required long Lost { get; init; }

    /// <summary>Why the last attempt failed.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("since")]
    public long? Since { get; init; }

    /// <summary>Existing objects are being copied.</summary>
    [JsonPropertyName("syncing")]
    public bool? Syncing { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record NotificationRule
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>Name of a web hook.</summary>
    [JsonPropertyName("target")]
    public required string Target { get; init; }

    /// <summary>Such as s3:ObjectCreated:*.</summary>
    [JsonPropertyName("events")]
    public required IReadOnlyList<string> Events { get; init; }

    /// <summary>Prefix.</summary>
    [JsonPropertyName("prefix")]
    public string? Prefix { get; init; }

    /// <summary>Suffix.</summary>
    [JsonPropertyName("suffix")]
    public string? Suffix { get; init; }

    /// <summary>Queue.</summary>
    [JsonPropertyName("queue")]
    public Queue? Queue { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ReplicationRule
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>Enabled.</summary>
    [JsonPropertyName("enabled")]
    public required bool Enabled { get; init; }

    /// <summary>Name of an S3 server.</summary>
    [JsonPropertyName("target")]
    public required string Target { get; init; }

    /// <summary>Bucket on that server.</summary>
    [JsonPropertyName("bucket")]
    public required string Bucket { get; init; }

    /// <summary>Prefix.</summary>
    [JsonPropertyName("prefix")]
    public string? Prefix { get; init; }

    /// <summary>Also delete there what is deleted here.</summary>
    [JsonPropertyName("deletes")]
    public bool? Deletes { get; init; }

    /// <summary>Copy the objects that exist already.</summary>
    [JsonPropertyName("existing")]
    public bool? Existing { get; init; }

    /// <summary>Queue.</summary>
    [JsonPropertyName("queue")]
    public Queue? Queue { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record Target
{
    /// <summary>Name.</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>One of webhook, s3.</summary>
    [JsonPropertyName("kind")]
    public required string Kind { get; init; }

    /// <summary>Url.</summary>
    [JsonPropertyName("url")]
    public required string Url { get; init; }

    /// <summary>Region.</summary>
    [JsonPropertyName("region")]
    public required string Region { get; init; }

    /// <summary>Access key.</summary>
    [JsonPropertyName("access_key")]
    public required string AccessKey { get; init; }

    /// <summary>Has secret.</summary>
    [JsonPropertyName("has_secret")]
    public required bool HasSecret { get; init; }

    /// <summary>Certificate authority in PEM format; empty: the public ones.</summary>
    [JsonPropertyName("ca")]
    public required string Ca { get; init; }

    /// <summary>Buckets that use it.</summary>
    [JsonPropertyName("buckets")]
    public required IReadOnlyList<string> Buckets { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record DiskCheck
{
    /// <summary>Unix seconds; null: requested, not begun.</summary>
    [JsonPropertyName("started_at")]
    public long? StartedAt { get; init; }

    /// <summary>Unix seconds; null: running.</summary>
    [JsonPropertyName("finished_at")]
    public long? FinishedAt { get; init; }

    /// <summary>Chunks.</summary>
    [JsonPropertyName("chunks")]
    public required long Chunks { get; init; }

    /// <summary>Bytes.</summary>
    [JsonPropertyName("bytes")]
    public required long Bytes { get; init; }

    /// <summary>Bad copies that are replaced from good ones.</summary>
    [JsonPropertyName("replaced")]
    public required long Replaced { get; init; }

    /// <summary>Bad copies without a good one.</summary>
    [JsonPropertyName("lost")]
    public required long Lost { get; init; }

    /// <summary>Lost objects.</summary>
    [JsonPropertyName("lost_objects")]
    public required IReadOnlyList<string> LostObjects { get; init; }

    /// <summary>Why the check ended early.</summary>
    [JsonPropertyName("stopped")]
    public string? Stopped { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ObjectVersion
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>Latest.</summary>
    [JsonPropertyName("latest")]
    public required bool Latest { get; init; }

    /// <summary>Marker.</summary>
    [JsonPropertyName("marker")]
    public required bool Marker { get; init; }

    /// <summary>Size.</summary>
    [JsonPropertyName("size")]
    public long? Size { get; init; }

    /// <summary>Etag.</summary>
    [JsonPropertyName("etag")]
    public string? Etag { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("modified")]
    public required long Modified { get; init; }

    /// <summary>Legal hold.</summary>
    [JsonPropertyName("legal_hold")]
    public required bool LegalHold { get; init; }

    /// <summary>Retention.</summary>
    [JsonPropertyName("retention")]
    public ObjectVersionRetention? Retention { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ObjectVersionRetention
{
    /// <summary>One of GOVERNANCE, COMPLIANCE.</summary>
    [JsonPropertyName("mode")]
    public required string Mode { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("until")]
    public required long Until { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record Provider
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>Display name.</summary>
    [JsonPropertyName("display_name")]
    public required string DisplayName { get; init; }

    /// <summary>Enabled.</summary>
    [JsonPropertyName("enabled")]
    public required bool Enabled { get; init; }

    /// <summary>Issuer.</summary>
    [JsonPropertyName("issuer")]
    public required string Issuer { get; init; }

    /// <summary>Client id.</summary>
    [JsonPropertyName("client_id")]
    public required string ClientId { get; init; }

    /// <summary>Write only; leave out to keep it.</summary>
    [JsonPropertyName("client_secret")]
    public string? ClientSecret { get; init; }

    /// <summary>Scopes.</summary>
    [JsonPropertyName("scopes")]
    public required IReadOnlyList<string> Scopes { get; init; }

    /// <summary>Username claim.</summary>
    [JsonPropertyName("username_claim")]
    public required string UsernameClaim { get; init; }

    /// <summary>Groups claim.</summary>
    [JsonPropertyName("groups_claim")]
    public string? GroupsClaim { get; init; }

    /// <summary>Group mappings.</summary>
    [JsonPropertyName("group_mappings")]
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? GroupMappings { get; init; }

    /// <summary>Default groups.</summary>
    [JsonPropertyName("default_groups")]
    public IReadOnlyList<string>? DefaultGroups { get; init; }

    /// <summary>Create an account at the first sign-in.</summary>
    [JsonPropertyName("create_users")]
    public required bool CreateUsers { get; init; }

    /// <summary>Only when changing a provider.</summary>
    [JsonPropertyName("remove_client_secret")]
    public bool? RemoveClientSecret { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record Cluster
{
    /// <summary>One of standalone, distributed.</summary>
    [JsonPropertyName("mode")]
    public required string Mode { get; init; }

    /// <summary>Node.</summary>
    [JsonPropertyName("node")]
    public required long Node { get; init; }

    /// <summary>Leader.</summary>
    [JsonPropertyName("leader")]
    public long? Leader { get; init; }

    /// <summary>Voters.</summary>
    [JsonPropertyName("voters")]
    public required ClusterVoters Voters { get; init; }

    /// <summary>Nodes.</summary>
    [JsonPropertyName("nodes")]
    public required IReadOnlyList<ClusterNode> Nodes { get; init; }

    /// <summary>Disks.</summary>
    [JsonPropertyName("disks")]
    public required IReadOnlyList<ClusterDisk> Disks { get; init; }

    /// <summary>Repair.</summary>
    [JsonPropertyName("repair")]
    public required ClusterRepair Repair { get; init; }

    /// <summary>Scrub.</summary>
    [JsonPropertyName("scrub")]
    public required ClusterScrub Scrub { get; init; }

    /// <summary>Rebalance.</summary>
    [JsonPropertyName("rebalance")]
    public required ClusterRebalance Rebalance { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ClusterVoters
{
    /// <summary>Total.</summary>
    [JsonPropertyName("total")]
    public required long Total { get; init; }

    /// <summary>Online.</summary>
    [JsonPropertyName("online")]
    public required long Online { get; init; }

    /// <summary>Needed.</summary>
    [JsonPropertyName("needed")]
    public required long Needed { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ClusterNode
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required long Id { get; init; }

    /// <summary>Address.</summary>
    [JsonPropertyName("address")]
    public string? Address { get; init; }

    /// <summary>One of leader, follower, joining, not a member.</summary>
    [JsonPropertyName("role")]
    public required string Role { get; init; }

    /// <summary>Online.</summary>
    [JsonPropertyName("online")]
    public required bool Online { get; init; }

    /// <summary>This.</summary>
    [JsonPropertyName("this")]
    public required bool This { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ClusterDisk
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>Node.</summary>
    [JsonPropertyName("node")]
    public long? Node { get; init; }

    /// <summary>One of online, missing, lost.</summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>In use.</summary>
    [JsonPropertyName("in_use")]
    public required bool InUse { get; init; }

    /// <summary>Size bytes.</summary>
    [JsonPropertyName("size_bytes")]
    public long? SizeBytes { get; init; }

    /// <summary>Free bytes.</summary>
    [JsonPropertyName("free_bytes")]
    public long? FreeBytes { get; init; }

    /// <summary>False if too little space is left for new data.</summary>
    [JsonPropertyName("accepts_data")]
    public bool? AcceptsData { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ClusterRepair
{
    /// <summary>Queued.</summary>
    [JsonPropertyName("queued")]
    public required long Queued { get; init; }

    /// <summary>More.</summary>
    [JsonPropertyName("more")]
    public required bool More { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ClusterScrub
{
    /// <summary>Every disk is checked so often; 0: never.</summary>
    [JsonPropertyName("days")]
    public required long Days { get; init; }

    /// <summary>By disk id.</summary>
    [JsonPropertyName("disks")]
    public required IReadOnlyDictionary<string, DiskCheck> Disks { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ClusterRebalance
{
    /// <summary>Running.</summary>
    [JsonPropertyName("running")]
    public required bool Running { get; init; }

    /// <summary>Started at.</summary>
    [JsonPropertyName("started_at")]
    public long? StartedAt { get; init; }

    /// <summary>Finished at.</summary>
    [JsonPropertyName("finished_at")]
    public long? FinishedAt { get; init; }

    /// <summary>Checked.</summary>
    [JsonPropertyName("checked")]
    public required long Checked { get; init; }

    /// <summary>Moved.</summary>
    [JsonPropertyName("moved")]
    public required long Moved { get; init; }

    /// <summary>Bytes.</summary>
    [JsonPropertyName("bytes")]
    public required long Bytes { get; init; }

    /// <summary>Failed.</summary>
    [JsonPropertyName("failed")]
    public required long Failed { get; init; }

    /// <summary>Why it does not go on at the moment.</summary>
    [JsonPropertyName("waiting")]
    public string? Waiting { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record StartMfaEnrollmentResult
{
    /// <summary>Secret.</summary>
    [JsonPropertyName("secret")]
    public required string Secret { get; init; }

    /// <summary>Otpauth uri.</summary>
    [JsonPropertyName("otpauth_uri")]
    public required string OtpauthUri { get; init; }

    /// <summary>Enrollment token.</summary>
    [JsonPropertyName("enrollment_token")]
    public required string EnrollmentToken { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record FinishMfaEnrollmentResult
{
    /// <summary>Status.</summary>
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /// <summary>Recovery codes.</summary>
    [JsonPropertyName("recovery_codes")]
    public required IReadOnlyList<string> RecoveryCodes { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListBucketsResult
{
    /// <summary>Buckets.</summary>
    [JsonPropertyName("buckets")]
    public required IReadOnlyList<Bucket> Buckets { get; init; }

    /// <summary>Can create.</summary>
    [JsonPropertyName("can_create")]
    public required bool CanCreate { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record GetBucketPolicyResult
{
    /// <summary>Document.</summary>
    [JsonPropertyName("document")]
    public string? Document { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record SetBucketObjectLockDefault
{
    /// <summary>One of GOVERNANCE, COMPLIANCE.</summary>
    [JsonPropertyName("mode")]
    public required string Mode { get; init; }

    /// <summary>Period.</summary>
    [JsonPropertyName("period")]
    public required long Period { get; init; }

    /// <summary>Years.</summary>
    [JsonPropertyName("years")]
    public required bool Years { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record GetBucketLifecycleResult
{
    /// <summary>Rules.</summary>
    [JsonPropertyName("rules")]
    public required IReadOnlyList<LifecycleRule> Rules { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record GetBucketNotificationsResult
{
    /// <summary>Rules.</summary>
    [JsonPropertyName("rules")]
    public required IReadOnlyList<NotificationRule> Rules { get; init; }

    /// <summary>Targets.</summary>
    [JsonPropertyName("targets")]
    public required IReadOnlyList<string> Targets { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record GetBucketReplicationResult
{
    /// <summary>Rules.</summary>
    [JsonPropertyName("rules")]
    public required IReadOnlyList<ReplicationRule> Rules { get; init; }

    /// <summary>Targets.</summary>
    [JsonPropertyName("targets")]
    public required IReadOnlyList<string> Targets { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListTargetsResult
{
    /// <summary>Targets.</summary>
    [JsonPropertyName("targets")]
    public required IReadOnlyList<Target> Targets { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record TestTargetResult
{
    /// <summary>Ok.</summary>
    [JsonPropertyName("ok")]
    public required bool Ok { get; init; }

    /// <summary>Message.</summary>
    [JsonPropertyName("message")]
    public required string Message { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListObjectVersionsResult
{
    /// <summary>Versions.</summary>
    [JsonPropertyName("versions")]
    public required IReadOnlyList<ObjectVersion> Versions { get; init; }

    /// <summary>More.</summary>
    [JsonPropertyName("more")]
    public required bool More { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListDeletedObjectsResult
{
    /// <summary>Entries.</summary>
    [JsonPropertyName("entries")]
    public required IReadOnlyList<ListDeletedObjectsResultEntry> Entries { get; init; }

    /// <summary>Next.</summary>
    [JsonPropertyName("next")]
    public string? Next { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListDeletedObjectsResultEntry
{
    /// <summary>Key.</summary>
    [JsonPropertyName("key")]
    public required string Key { get; init; }

    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("deleted_at")]
    public required long DeletedAt { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record GetSharingResult
{
    /// <summary>Enabled.</summary>
    [JsonPropertyName("enabled")]
    public required bool Enabled { get; init; }

    /// <summary>Base.</summary>
    [JsonPropertyName("base")]
    public string? Base { get; init; }

    /// <summary>Public.</summary>
    [JsonPropertyName("public")]
    public required IReadOnlyList<GetSharingResultPublic> Public { get; init; }

    /// <summary>Links.</summary>
    [JsonPropertyName("links")]
    public required IReadOnlyList<Link> Links { get; init; }

    /// <summary>Can publish all.</summary>
    [JsonPropertyName("can_publish_all")]
    public required bool CanPublishAll { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record GetSharingResultPublic
{
    /// <summary>Path.</summary>
    [JsonPropertyName("path")]
    public required string Path { get; init; }

    /// <summary>Address.</summary>
    [JsonPropertyName("address")]
    public required string Address { get; init; }

    /// <summary>By.</summary>
    [JsonPropertyName("by")]
    public required string By { get; init; }

    /// <summary>Unix seconds.</summary>
    [JsonPropertyName("at")]
    public required long At { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record SetPublicResult
{
    /// <summary>Address.</summary>
    [JsonPropertyName("address")]
    public required string Address { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record PutObjectResult
{
    /// <summary>Etag.</summary>
    [JsonPropertyName("etag")]
    public required string Etag { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record BeginUploadResult
{
    /// <summary>Id.</summary>
    [JsonPropertyName("id")]
    public required string Id { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record UploadPartResult
{
    /// <summary>Etag.</summary>
    [JsonPropertyName("etag")]
    public required string Etag { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record CompleteUploadPart
{
    /// <summary>Part.</summary>
    [JsonPropertyName("part")]
    public required long Part { get; init; }

    /// <summary>Etag.</summary>
    [JsonPropertyName("etag")]
    public required string Etag { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record CompleteUploadResult
{
    /// <summary>Etag.</summary>
    [JsonPropertyName("etag")]
    public required string Etag { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListUsersResult
{
    /// <summary>Users.</summary>
    [JsonPropertyName("users")]
    public required IReadOnlyList<User> Users { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListUserKeysResult
{
    /// <summary>Access keys.</summary>
    [JsonPropertyName("access_keys")]
    public required IReadOnlyList<AccessKey> AccessKeys { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListGroupsResult
{
    /// <summary>Groups.</summary>
    [JsonPropertyName("groups")]
    public required IReadOnlyList<Group> Groups { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record CheckPolicyResult
{
    /// <summary>Valid.</summary>
    [JsonPropertyName("valid")]
    public required bool Valid { get; init; }

    /// <summary>Path.</summary>
    [JsonPropertyName("path")]
    public string? Path { get; init; }

    /// <summary>Message.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record SimulateResult
{
    /// <summary>Allowed.</summary>
    [JsonPropertyName("allowed")]
    public required bool Allowed { get; init; }

    /// <summary>Reason.</summary>
    [JsonPropertyName("reason")]
    public required string Reason { get; init; }

    /// <summary>Matched.</summary>
    [JsonPropertyName("matched")]
    public required IReadOnlyList<JsonElement> Matched { get; init; }
}

/// <summary>Part of an answer or a request. What the server may leave out is null.</summary>
public sealed record ListAllKeysResult
{
    /// <summary>Keys.</summary>
    [JsonPropertyName("keys")]
    public required IReadOnlyList<AccessKey> Keys { get; init; }
}

public sealed partial class NoglobeClient
{
    /// <summary>Begin two-factor enrollment.</summary>
    public Task<StartMfaEnrollmentResult> StartMfaEnrollmentAsync(string? currentPassword = null, CancellationToken cancel = default) =>
        CallAsync<StartMfaEnrollmentResult>("POST", "/auth/mfa/enroll/start", Body(("current_password", currentPassword)), cancel);

    /// <summary>Confirm two-factor enrollment.</summary>
    public Task<FinishMfaEnrollmentResult> FinishMfaEnrollmentAsync(string enrollmentToken, string code, CancellationToken cancel = default) =>
        CallAsync<FinishMfaEnrollmentResult>("POST", "/auth/mfa/enroll/finish", Body(("enrollment_token", enrollmentToken), ("code", code)), cancel);

    /// <summary>Who is signed in, and what they may administer.</summary>
    public Task<SessionInfo> GetSessionAsync(CancellationToken cancel = default) =>
        CallAsync<SessionInfo>("GET", "/auth/session", null, cancel);

    /// <summary>Change your password.</summary>
    public Task ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken cancel = default) =>
        CallAsync("POST", "/auth/password", Body(("current_password", currentPassword), ("new_password", newPassword)), cancel);

    /// <summary>Providers offered on the sign-in page.</summary>
    public Task<JsonElement> ListSignInProvidersAsync(CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", "/auth/providers", null, cancel);

    /// <summary>List buckets.</summary>
    public Task<ListBucketsResult> ListBucketsAsync(CancellationToken cancel = default) =>
        CallAsync<ListBucketsResult>("GET", "/buckets", null, cancel);

    /// <summary>Create a bucket.</summary>
    public Task CreateBucketAsync(string name, bool? versioning = null, bool? objectLock = null, bool? encryption = null, CancellationToken cancel = default) =>
        CallAsync("POST", "/buckets", Body(("name", name), ("versioning", versioning), ("object_lock", objectLock), ("encryption", encryption)), cancel);

    /// <summary>Details of a bucket.</summary>
    public Task<JsonElement> GetBucketAsync(string bucket, CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", Path("/buckets/{bucket}", bucket), null, cancel);

    /// <summary>Delete an empty bucket.</summary>
    public Task DeleteBucketAsync(string bucket, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/buckets/{bucket}", bucket), null, cancel);

    /// <summary>Read the bucket policy.</summary>
    public Task<GetBucketPolicyResult> GetBucketPolicyAsync(string bucket, CancellationToken cancel = default) =>
        CallAsync<GetBucketPolicyResult>("GET", Path("/buckets/{bucket}/policy", bucket), null, cancel);

    /// <summary>Replace the bucket policy.</summary>
    public Task PutBucketPolicyAsync(string bucket, string document, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/policy", bucket), Body(("document", document)), cancel);

    /// <summary>Remove the bucket policy.</summary>
    public Task DeleteBucketPolicyAsync(string bucket, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/buckets/{bucket}/policy", bucket), null, cancel);

    /// <summary>Turn versioning on or suspend it.</summary>
    public Task SetBucketVersioningAsync(string bucket, bool enabled, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/versioning", bucket), Body(("enabled", enabled)), cancel);

    /// <summary>Encrypt new objects on disk.</summary>
    public Task SetBucketEncryptionAsync(string bucket, bool enabled, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/encryption", bucket), Body(("enabled", enabled)), cancel);

    /// <summary>Turn object lock on, or change the default retention.</summary>
    public Task SetBucketObjectLockAsync(string bucket, SetBucketObjectLockDefault? @default, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/object-lock", bucket), Body(("default", @default)), cancel);

    /// <summary>Read the lifecycle rules.</summary>
    public Task<GetBucketLifecycleResult> GetBucketLifecycleAsync(string bucket, CancellationToken cancel = default) =>
        CallAsync<GetBucketLifecycleResult>("GET", Path("/buckets/{bucket}/lifecycle", bucket), null, cancel);

    /// <summary>Replace the lifecycle rules; an empty list removes them.</summary>
    public Task PutBucketLifecycleAsync(string bucket, IReadOnlyList<LifecycleRule> rules, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/lifecycle", bucket), Body(("rules", rules)), cancel);

    /// <summary>Replace the tags of a bucket.</summary>
    public Task PutBucketTagsAsync(string bucket, IReadOnlyDictionary<string, string> tags, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/tags", bucket), Body(("tags", tags)), cancel);

    /// <summary>Replace the rules for web pages of other origins; an empty list removes them.</summary>
    public Task PutBucketCorsAsync(string bucket, IReadOnlyList<CorsRule> rules, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/cors", bucket), Body(("rules", rules)), cancel);

    /// <summary>Read the notification rules and what waits to be sent.</summary>
    public Task<GetBucketNotificationsResult> GetBucketNotificationsAsync(string bucket, CancellationToken cancel = default) =>
        CallAsync<GetBucketNotificationsResult>("GET", Path("/buckets/{bucket}/notifications", bucket), null, cancel);

    /// <summary>Replace the notification rules; the field queue is ignored.</summary>
    public Task PutBucketNotificationsAsync(string bucket, IReadOnlyList<NotificationRule> rules, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/notifications", bucket), Body(("rules", rules)), cancel);

    /// <summary>Read the replication rules and what waits to be sent.</summary>
    public Task<GetBucketReplicationResult> GetBucketReplicationAsync(string bucket, CancellationToken cancel = default) =>
        CallAsync<GetBucketReplicationResult>("GET", Path("/buckets/{bucket}/replication", bucket), null, cancel);

    /// <summary>Replace the replication rules; the field queue is ignored.</summary>
    public Task PutBucketReplicationAsync(string bucket, IReadOnlyList<ReplicationRule> rules, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/replication", bucket), Body(("rules", rules)), cancel);

    /// <summary>Copy all objects again that the other side does not have.</summary>
    public Task SyncBucketReplicationAsync(string bucket, string id, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/buckets/{bucket}/replication/sync", bucket), Body(("id", id)), cancel);

    /// <summary>List web hooks and S3 servers.</summary>
    public Task<ListTargetsResult> ListTargetsAsync(CancellationToken cancel = default) =>
        CallAsync<ListTargetsResult>("GET", "/admin/targets", null, cancel);

    /// <summary>Add a web hook or an S3 server.</summary>
    public Task CreateTargetAsync(string name, string kind, string url, string? region = null, string? accessKey = null, string? secret = null, string? ca = null, CancellationToken cancel = default) =>
        CallAsync("POST", "/admin/targets", Body(("name", name), ("kind", kind), ("url", url), ("region", region), ("access_key", accessKey), ("secret", secret), ("ca", ca)), cancel);

    /// <summary>Change a target.</summary>
    public Task PutTargetAsync(string target, string kind, string url, string? region = null, string? accessKey = null, string? secret = null, string? ca = null, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/admin/targets/{name}", target), Body(("kind", kind), ("url", url), ("region", region), ("access_key", accessKey), ("secret", secret), ("ca", ca)), cancel);

    /// <summary>Remove a target that no bucket uses.</summary>
    public Task DeleteTargetAsync(string target, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/admin/targets/{name}", target), null, cancel);

    /// <summary>Try to reach a target with its credentials.</summary>
    public Task<TestTargetResult> TestTargetAsync(string target, CancellationToken cancel = default) =>
        CallAsync<TestTargetResult>("POST", Path("/admin/targets/{name}/test", target), null, cancel);

    /// <summary>Replace the tags of an object.</summary>
    public Task PutObjectTagsAsync(string bucket, string key, IReadOnlyDictionary<string, string> tags, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/buckets/{bucket}/object/tags", bucket) + Query(("key", key)), Body(("tags", tags)), cancel);

    /// <summary>Versions of one object, newest first.</summary>
    public Task<ListObjectVersionsResult> ListObjectVersionsAsync(string bucket, string key, CancellationToken cancel = default) =>
        CallAsync<ListObjectVersionsResult>("GET", Path("/buckets/{bucket}/versions", bucket) + Query(("key", key)), null, cancel);

    /// <summary>Make a version the current one, or delete it for good.</summary>
    public Task ChangeObjectVersionAsync(string bucket, string key, string id, string action, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/buckets/{bucket}/versions", bucket), Body(("key", key), ("id", id), ("action", action)), cancel);

    /// <summary>Objects hidden by a delete marker.</summary>
    public Task<ListDeletedObjectsResult> ListDeletedObjectsAsync(string bucket, string? prefix = null, string? after = null, CancellationToken cancel = default) =>
        CallAsync<ListDeletedObjectsResult>("GET", Path("/buckets/{bucket}/deleted", bucket) + Query(("prefix", prefix), ("after", after)), null, cancel);

    /// <summary>Bring a deleted object back.</summary>
    public Task UndeleteObjectAsync(string bucket, string key, string id, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/buckets/{bucket}/undelete", bucket), Body(("key", key), ("id", id)), cancel);

    /// <summary>List one folder level.</summary>
    public Task<JsonElement> ListObjectsAsync(string bucket, string? prefix = null, string? after = null, CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", Path("/buckets/{bucket}/objects", bucket) + Query(("prefix", prefix), ("after", after)), null, cancel);

    /// <summary>What people without an account can read.</summary>
    public Task<GetSharingResult> GetSharingAsync(string bucket, string? key = null, CancellationToken cancel = default) =>
        CallAsync<GetSharingResult>("GET", Path("/buckets/{bucket}/sharing", bucket) + Query(("key", key)), null, cancel);

    /// <summary>Make an object, a folder or the bucket public or private.</summary>
    public Task<SetPublicResult> SetPublicAsync(string bucket, string path, bool @public, CancellationToken cancel = default) =>
        CallAsync<SetPublicResult>("PUT", Path("/buckets/{bucket}/sharing/public", bucket), Body(("path", path), ("public", @public)), cancel);

    /// <summary>Create a link to an object.</summary>
    public Task<Link> CreateLinkAsync(string bucket, string key, long seconds, bool download, CancellationToken cancel = default) =>
        CallAsync<Link>("POST", Path("/buckets/{bucket}/sharing/links", bucket), Body(("key", key), ("seconds", seconds), ("download", download)), cancel);

    /// <summary>End a link.</summary>
    public Task EndLinkAsync(string bucket, string id, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/buckets/{bucket}/sharing/links", bucket) + Query(("id", id)), null, cancel);

    /// <summary>Details of an object.</summary>
    public Task<JsonElement> GetObjectDetailsAsync(string bucket, string key, CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", Path("/buckets/{bucket}/object", bucket) + Query(("key", key)), null, cancel);

    /// <summary>Upload an object (the body is its content).</summary>
    public Task<PutObjectResult> PutObjectAsync(string bucket, Stream data, string key, bool? overwrite = null, CancellationToken cancel = default) =>
        SendAsync<PutObjectResult>("PUT", Path("/buckets/{bucket}/object", bucket) + Query(("key", key), ("overwrite", overwrite)), data, cancel);

    /// <summary>Download an object.</summary>
    public Task<Stream> GetObjectAsync(string bucket, string key, string? version = null, CancellationToken cancel = default) =>
        OpenAsync("GET", Path("/buckets/{bucket}/download", bucket) + Query(("key", key), ("version", version)), cancel);

    /// <summary>Delete keys or a whole prefix, up to 500 objects per call.</summary>
    public Task DeleteObjectsAsync(string bucket, IReadOnlyList<string>? keys = null, string? prefix = null, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/buckets/{bucket}/delete", bucket), Body(("keys", keys), ("prefix", prefix)), cancel);

    /// <summary>Unfinished multipart uploads.</summary>
    public Task<JsonElement> ListUploadsAsync(string bucket, CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", Path("/buckets/{bucket}/uploads", bucket), null, cancel);

    /// <summary>Begin to upload a large object in parts.</summary>
    public Task<BeginUploadResult> BeginUploadAsync(string bucket, string key, string? contentType = null, bool? overwrite = null, CancellationToken cancel = default) =>
        CallAsync<BeginUploadResult>("POST", Path("/buckets/{bucket}/uploads", bucket), Body(("key", key), ("content_type", contentType), ("overwrite", overwrite)), cancel);

    /// <summary>Abort a multipart upload.</summary>
    public Task AbortUploadAsync(string bucket, string key, string id, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/buckets/{bucket}/uploads", bucket) + Query(("key", key), ("id", id)), null, cancel);

    /// <summary>Upload one part (the body is its content): 5 MiB to 5 GiB, the last may be smaller.</summary>
    public Task<UploadPartResult> UploadPartAsync(string bucket, Stream data, string key, string id, long part, CancellationToken cancel = default) =>
        SendAsync<UploadPartResult>("PUT", Path("/buckets/{bucket}/uploads/part", bucket) + Query(("key", key), ("id", id), ("part", part)), data, cancel);

    /// <summary>Make an object of the parts.</summary>
    public Task<CompleteUploadResult> CompleteUploadAsync(string bucket, string key, string id, IReadOnlyList<CompleteUploadPart> parts, bool? overwrite = null, CancellationToken cancel = default) =>
        CallAsync<CompleteUploadResult>("POST", Path("/buckets/{bucket}/uploads/complete", bucket), Body(("key", key), ("id", id), ("parts", parts), ("overwrite", overwrite)), cancel);

    /// <summary>List users.</summary>
    public Task<ListUsersResult> ListUsersAsync(CancellationToken cancel = default) =>
        CallAsync<ListUsersResult>("GET", "/iam/users", null, cancel);

    /// <summary>Create a user.</summary>
    public Task CreateUserAsync(string name, string? password = null, IReadOnlyList<string>? policies = null, IReadOnlyList<string>? groups = null, CancellationToken cancel = default) =>
        CallAsync("POST", "/iam/users", Body(("name", name), ("password", password), ("policies", policies), ("groups", groups)), cancel);

    /// <summary>Details of a user.</summary>
    public Task<UserDetail> GetUserAsync(string user, CancellationToken cancel = default) =>
        CallAsync<UserDetail>("GET", Path("/iam/users/{name}", user), null, cancel);

    /// <summary>Delete a user.</summary>
    public Task DeleteUserAsync(string user, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/users/{name}", user), null, cancel);

    /// <summary>Enable or disable a user.</summary>
    public Task SetUserStatusAsync(string user, string status, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/iam/users/{name}/status", user), Body(("status", status)), cancel);

    /// <summary>Set a user's password.</summary>
    public Task SetUserPasswordAsync(string user, string password, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/iam/users/{name}/password", user), Body(("password", password)), cancel);

    /// <summary>Remove a user's second factor.</summary>
    public Task ResetUserMfaAsync(string user, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/iam/users/{name}/mfa/reset", user), null, cancel);

    /// <summary>Attach a policy.</summary>
    public Task AttachUserPolicyAsync(string user, string policy, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/iam/users/{name}/policies", user), Body(("policy", policy)), cancel);

    /// <summary>Detach a policy.</summary>
    public Task DetachUserPolicyAsync(string user, string policy, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/users/{name}/policies/{policy}", user, policy), null, cancel);

    /// <summary>Open sessions of a user.</summary>
    public Task<JsonElement> ListUserSessionsAsync(string user, CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", Path("/iam/users/{name}/sessions", user), null, cancel);

    /// <summary>End a session.</summary>
    public Task EndSessionAsync(string sessionId, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/sessions/{id}", sessionId), null, cancel);

    /// <summary>List a user's access keys.</summary>
    public Task<ListUserKeysResult> ListUserKeysAsync(string user, CancellationToken cancel = default) =>
        CallAsync<ListUserKeysResult>("GET", Path("/iam/users/{name}/keys", user), null, cancel);

    /// <summary>Create an access key or service account.</summary>
    public Task<NewAccessKey> CreateKeyAsync(string user, string? description = null, long? expiresInDays = null, string? policy = null, CancellationToken cancel = default) =>
        CallAsync<NewAccessKey>("POST", Path("/iam/users/{name}/keys", user), Body(("description", description), ("expires_in_days", expiresInDays), ("policy", policy)), cancel);

    /// <summary>Enable or disable a key.</summary>
    public Task SetKeyStatusAsync(string keyId, string status, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/iam/keys/{id}/status", keyId), Body(("status", status)), cancel);

    /// <summary>Delete a key.</summary>
    public Task DeleteKeyAsync(string keyId, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/keys/{id}", keyId), null, cancel);

    /// <summary>List groups.</summary>
    public Task<ListGroupsResult> ListGroupsAsync(CancellationToken cancel = default) =>
        CallAsync<ListGroupsResult>("GET", "/iam/groups", null, cancel);

    /// <summary>Create a group.</summary>
    public Task CreateGroupAsync(string name, CancellationToken cancel = default) =>
        CallAsync("POST", "/iam/groups", Body(("name", name)), cancel);

    /// <summary>Details of a group.</summary>
    public Task<Group> GetGroupAsync(string group, CancellationToken cancel = default) =>
        CallAsync<Group>("GET", Path("/iam/groups/{name}", group), null, cancel);

    /// <summary>Delete a group.</summary>
    public Task DeleteGroupAsync(string group, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/groups/{name}", group), null, cancel);

    /// <summary>Add a member.</summary>
    public Task AddGroupMemberAsync(string group, string user, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/iam/groups/{name}/members", group), Body(("user", user)), cancel);

    /// <summary>Remove a member.</summary>
    public Task RemoveGroupMemberAsync(string group, string user, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/groups/{name}/members/{user}", group, user), null, cancel);

    /// <summary>Attach a policy.</summary>
    public Task AttachGroupPolicyAsync(string group, string policy, CancellationToken cancel = default) =>
        CallAsync("POST", Path("/iam/groups/{name}/policies", group), Body(("policy", policy)), cancel);

    /// <summary>Detach a policy.</summary>
    public Task DetachGroupPolicyAsync(string group, string policy, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/groups/{name}/policies/{policy}", group, policy), null, cancel);

    /// <summary>List policies.</summary>
    public Task<JsonElement> ListPoliciesAsync(CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", "/iam/policies", null, cancel);

    /// <summary>Create or change a policy.</summary>
    public Task PutPolicyAsync(string name, string document, CancellationToken cancel = default) =>
        CallAsync("POST", "/iam/policies", Body(("name", name), ("document", document)), cancel);

    /// <summary>A policy with its versions.</summary>
    public Task<JsonElement> GetPolicyAsync(string policy, CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", Path("/iam/policies/{name}", policy), null, cancel);

    /// <summary>Delete a policy.</summary>
    public Task DeletePolicyAsync(string policy, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/policies/{name}", policy), null, cancel);

    /// <summary>Check a document without saving.</summary>
    public Task<CheckPolicyResult> CheckPolicyAsync(string document, CancellationToken cancel = default) =>
        CallAsync<CheckPolicyResult>("POST", "/iam/policy-check", Body(("document", document)), cancel);

    /// <summary>Known actions, conditions and operators.</summary>
    public Task<JsonElement> GetPolicyCatalogueAsync(CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", "/iam/policy-catalogue", null, cancel);

    /// <summary>Would this request be allowed?.</summary>
    public Task<SimulateResult> SimulateAsync(string user, string action, string resource, IReadOnlyDictionary<string, IReadOnlyList<string>>? context = null, CancellationToken cancel = default) =>
        CallAsync<SimulateResult>("POST", "/iam/simulate", Body(("user", user), ("action", action), ("resource", resource), ("context", context)), cancel);

    /// <summary>List providers.</summary>
    public Task<JsonElement> ListIdentityProvidersAsync(CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", "/iam/identity-providers", null, cancel);

    /// <summary>Add a provider.</summary>
    public Task CreateIdentityProviderAsync(string displayName, bool enabled, string issuer, string clientId, IReadOnlyList<string> scopes, string usernameClaim, bool createUsers, string? id = null, string? clientSecret = null, string? groupsClaim = null, IReadOnlyDictionary<string, IReadOnlyList<string>>? groupMappings = null, IReadOnlyList<string>? defaultGroups = null, bool? removeClientSecret = null, CancellationToken cancel = default) =>
        CallAsync("POST", "/iam/identity-providers", Body(("display_name", displayName), ("enabled", enabled), ("issuer", issuer), ("client_id", clientId), ("scopes", scopes), ("username_claim", usernameClaim), ("create_users", createUsers), ("id", id), ("client_secret", clientSecret), ("groups_claim", groupsClaim), ("group_mappings", groupMappings), ("default_groups", defaultGroups), ("remove_client_secret", removeClientSecret)), cancel);

    /// <summary>A provider.</summary>
    public Task<Provider> GetIdentityProviderAsync(string provider, CancellationToken cancel = default) =>
        CallAsync<Provider>("GET", Path("/iam/identity-providers/{id}", provider), null, cancel);

    /// <summary>Change a provider.</summary>
    public Task PutIdentityProviderAsync(string provider, string displayName, bool enabled, string issuer, string clientId, IReadOnlyList<string> scopes, string usernameClaim, bool createUsers, string? id = null, string? clientSecret = null, string? groupsClaim = null, IReadOnlyDictionary<string, IReadOnlyList<string>>? groupMappings = null, IReadOnlyList<string>? defaultGroups = null, bool? removeClientSecret = null, CancellationToken cancel = default) =>
        CallAsync("PUT", Path("/iam/identity-providers/{id}", provider), Body(("display_name", displayName), ("enabled", enabled), ("issuer", issuer), ("client_id", clientId), ("scopes", scopes), ("username_claim", usernameClaim), ("create_users", createUsers), ("id", id), ("client_secret", clientSecret), ("groups_claim", groupsClaim), ("group_mappings", groupMappings), ("default_groups", defaultGroups), ("remove_client_secret", removeClientSecret)), cancel);

    /// <summary>Remove a provider.</summary>
    public Task DeleteIdentityProviderAsync(string provider, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/iam/identity-providers/{id}", provider), null, cancel);

    /// <summary>Read a provider's configuration.</summary>
    public Task TestIdentityProviderAsync(string issuer, CancellationToken cancel = default) =>
        CallAsync("POST", "/iam/identity-provider-test", Body(("issuer", issuer)), cancel);

    /// <summary>Findings for the security center.</summary>
    public Task<JsonElement> GetSecurityOverviewAsync(CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", "/security/overview", null, cancel);

    /// <summary>Every access key.</summary>
    public Task<ListAllKeysResult> ListAllKeysAsync(CancellationToken cancel = default) =>
        CallAsync<ListAllKeysResult>("GET", "/security/keys", null, cancel);

    /// <summary>Every open session.</summary>
    public Task<JsonElement> ListAllSessionsAsync(CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", "/security/sessions", null, cancel);

    /// <summary>Version and disks of this node.</summary>
    public Task<JsonElement> GetSystemInfoAsync(CancellationToken cancel = default) =>
        CallAsync<JsonElement>("GET", "/system/info", null, cancel);

    /// <summary>Nodes, disks and repairs.</summary>
    public Task<Cluster> GetClusterAsync(CancellationToken cancel = default) =>
        CallAsync<Cluster>("GET", "/cluster", null, cancel);

    /// <summary>Declare a missing disk lost.</summary>
    public Task DeclareDiskLostAsync(string diskId, CancellationToken cancel = default) =>
        CallAsync("POST", "/cluster/lost-disks", Body(("disk_id", diskId)), cancel);

    /// <summary>Remove a stopped node.</summary>
    public Task RemoveNodeAsync(string node, CancellationToken cancel = default) =>
        CallAsync("DELETE", Path("/cluster/nodes/{id}", node), null, cancel);

    /// <summary>Check all stored data now.</summary>
    public Task CheckDisksAsync(CancellationToken cancel = default) =>
        CallAsync("POST", "/cluster/scrub", null, cancel);

    /// <summary>Start or stop moving data to disks and nodes that were added.</summary>
    public Task RebalanceAsync(bool running, CancellationToken cancel = default) =>
        CallAsync("POST", "/cluster/rebalance", Body(("running", running)), cancel);
}
