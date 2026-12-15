export interface AuthorizationPolicyDetailDto {
  /** consentDays */
  consentDays: any;
  /** accessTokenMinutes */
  accessTokenMinutes: any;
  /** refreshTokenDays */
  refreshTokenDays: any;
  /** authorizationCodeMinutes */
  authorizationCodeMinutes: any;
  /** sessionMinutes */
  sessionMinutes: any;
  /** rememberMeDays */
  rememberMeDays: any;
  /** requireConsent */
  requireConsent: boolean;
  /** allowPermanentConsent */
  allowPermanentConsent: boolean;
}
