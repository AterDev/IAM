import { ApplicationType } from 'src/app/services/api/models/entity/application-type.model';
import { ClientRegistrationStatus } from 'src/app/services/api/models/entity/client-registration-status.model';
import { ClientType } from 'src/app/services/api/models/entity/client-type.model';
import { ConsentType } from 'src/app/services/api/models/entity/consent-type.model';
import { AuthorizationPolicyDetailDto } from 'src/app/services/api/models/iammod/authorization-policy-detail-dto.model';
import { ClientDetailDto } from 'src/app/services/api/models/iammod/client-detail-dto.model';
import { OidcConfigurationDto } from 'src/app/services/api/models/iammod/oidc-configuration-dto.model';

// 只导出接入所需字段，避免带出密钥历史、审核信息及将来新增的敏感字段。
export function formatClientConfiguration(
  client: ClientDetailDto,
  policy: AuthorizationPolicyDetailDto | undefined,
  discovery: OidcConfigurationDto | null,
  discoveryUrl: string
): string {
  return JSON.stringify({
    clientId: client.clientId,
    displayName: client.displayName,
    description: client.description ?? null,
    clientType: client.type == null ? null : ClientType[client.type] ?? client.type,
    applicationType: client.applicationType == null ? null : ApplicationType[client.applicationType] ?? client.applicationType,
    registrationStatus: ClientRegistrationStatus[client.registrationStatus] ?? client.registrationStatus,
    requirePkce: client.requirePkce,
    consentType: client.consentType == null ? null : ConsentType[client.consentType] ?? client.consentType,
    redirectUris: client.redirectUris,
    postLogoutRedirectUris: client.postLogoutRedirectUris,
    backChannelLogoutUri: client.backChannelLogoutUri ?? null,
    scopes: client.scopes.map(({ name, required }) => ({ name, required })),
    resources: client.resources.map(({ name, displayName }) => ({ name, displayName })),
    discoveryUrl,
    oidc: discovery?.issuer ? {
      issuer: discovery.issuer,
      authorization_endpoint: discovery.authorization_endpoint,
      token_endpoint: discovery.token_endpoint,
      userinfo_endpoint: discovery.userinfo_endpoint,
      jwks_uri: discovery.jwks_uri,
      end_session_endpoint: discovery.end_session_endpoint,
      revocation_endpoint: discovery.revocation_endpoint,
      introspection_endpoint: discovery.introspection_endpoint,
      device_authorization_endpoint: discovery.device_authorization_endpoint
    } : null,
    effectiveAuthorizationPolicy: policy ? {
      consentDays: policy.consentDays,
      accessTokenMinutes: policy.accessTokenMinutes,
      refreshTokenDays: policy.refreshTokenDays,
      authorizationCodeMinutes: policy.authorizationCodeMinutes,
      sessionMinutes: policy.sessionMinutes,
      rememberMeDays: policy.rememberMeDays,
      requireConsent: policy.requireConsent,
      allowPermanentConsent: policy.allowPermanentConsent
    } : null
  }, null, 2);
}
