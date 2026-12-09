const cachedRoutes = /^\/(?:|login|account|catalog(?:\/categories|\/new|\/[^/]+)?|orders|customers|impersonation|inventory|pos|accounting|payments|content|engagement|advertising|promotions\/coupons|loyalty|returns|settings|shipping|reports|audit|style-guide)\/?$/;
const networkOnlyRoutes = /^\/(?:accounting|orders|payments|inventory)(?:\/|$)/;

export function isCachedAppRoute(pathname: string): boolean {
  return cachedRoutes.test(pathname);
}

export function isNetworkOnlyAppRoute(pathname: string): boolean {
  return networkOnlyRoutes.test(pathname);
}
