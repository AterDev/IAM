export interface AuthorizationPolicyUpdateDto {
  /** consentDays */
  consentDays?: any | null;
  /** accessTokenMinutes */
  accessTokenMinutes?: any | null;
  /** refreshTokenDays */
  refreshTokenDays?: any | null;
  /** authorizationCodeMinutes */
  authorizationCodeMinutes?: any | null;
  /** sessionMinutes */
  sessionMinutes?: any | null;
  /** rememberMeDays */
  rememberMeDays?: any | null;
  /** requireConsent */
  requireConsent?: boolean | null;
  /** allowPermanentConsent */
  allowPermanentConsent?: boolean | null;
}
