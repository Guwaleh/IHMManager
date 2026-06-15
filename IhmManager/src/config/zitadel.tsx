import type { AuthProviderProps } from "react-oidc-context";

export const zitadelConfig: AuthProviderProps = {
  authority: "https://demo-instance-hqely2.eu1.zitadel.cloud",
  client_id: "377592089757744864",
  // Derived from the current host so the same build works in dev and production.
  // The URI must still be registered as a valid redirect in the Zitadel console.
  redirect_uri: window.location.origin,
  post_logout_redirect_uri: window.location.origin,

  scope: "openid profile email urn:zitadel:iam:org:project:id:377590712213969215:aud urn:zitadel:iam:org:project:roles",

  // Removes the "?code=..." query string from the URL after login
  onSigninCallback: () => {
    window.history.replaceState({}, document.title, window.location.pathname);
  },
};