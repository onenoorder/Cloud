using EpicCloud.Api.Grpc;
using Grpc.Core;
using Grpc.Net.Client;
using System.Runtime.CompilerServices;

namespace EpicCloud.IntegrationTests.Support;

/// <summary>The built-in admin on localhost: changes the default password once per factory, then signs in with the new one.</summary>
public sealed class AdminSession
{
    public const string DefaultPassword = "admin";
    public const string ChangedPassword = "an-admin-passphrase-for-tests-42";

    private AdminSession(GrpcChannel channel, AuthResponse auth)
    {
        Account = new AuthService.AuthServiceClient(channel);
        Admin = new AdminService.AdminServiceClient(channel);
        Session = auth;
        Headers = new Metadata { { "authorization", "Bearer " + auth.AccessToken } };
    }

    public AuthService.AuthServiceClient Account { get; }

    public AdminService.AdminServiceClient Admin { get; }

    public AuthResponse Session { get; }

    public Metadata Headers { get; }

    private static readonly ConditionalWeakTable<EpicCloudFactory, Task<AdminSession>> Cache = new();

    /// <summary>One local admin session per factory, so many tests do not exhaust the login rate limit.</summary>
    public static Task<AdminSession> SignInAsync(EpicCloudFactory factory) => Cache.GetValue(factory, CreateAsync);

    private static async Task<AdminSession> CreateAsync(EpicCloudFactory factory)
    {
        GrpcChannel channel = factory.CreateGrpcChannel();
        AuthResponse auth = await LoginWithChangedPasswordAsync(new AuthService.AuthServiceClient(channel));
        return new AdminSession(channel, auth);
    }

    public static async Task<AuthResponse> LoginAsync(AuthService.AuthServiceClient account, string password, Metadata? headers = null) =>
        await account.LoginAsync(new LoginRequest { UserName = "admin", Password = password }, headers);

    public async Task SetStorageAccessAsync(string userName, bool approved)
    {
        UserSummary user = (await Admin.ListUsersAsync(new Empty(), Headers)).Users.Single(candidate => candidate.UserName == userName);
        await Admin.SetStorageAccessAsync(new SetStorageAccessRequest { UserId = user.Id, Approved = approved }, Headers);
    }

    public async Task<UserSummary> FindUserAsync(string userName) =>
        (await Admin.ListUsersAsync(new Empty(), Headers)).Users.Single(candidate => candidate.UserName == userName);

    private static async Task<AuthResponse> LoginWithChangedPasswordAsync(AuthService.AuthServiceClient account)
    {
        AuthResponse? changed = await TryLoginAsync(account, ChangedPassword);
        return changed ?? await ChangeDefaultPasswordAsync(account, await LoginAsync(account, DefaultPassword));
    }

    private static async Task<AuthResponse?> TryLoginAsync(AuthService.AuthServiceClient account, string password)
    {
        AuthResponse? response = null;
        try { response = await LoginAsync(account, password); }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unauthenticated) { response = null; }
        return response;
    }

    private static async Task<AuthResponse> ChangeDefaultPasswordAsync(AuthService.AuthServiceClient account, AuthResponse first)
    {
        Metadata headers = new() { { "authorization", "Bearer " + first.AccessToken } };
        await account.ChangePasswordAsync(new ChangePasswordRequest { CurrentPassword = DefaultPassword, NewPassword = ChangedPassword }, headers);
        return await LoginAsync(account, ChangedPassword);
    }
}
