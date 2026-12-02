const cachedRoutes = /^\/(?:|login|account|catalog(?:\/categories|\/new|\/[^/]+)?|orders|customers|impersonation|inventory|pos|accounting|payments|content|engagement|advertising|promotions\/coupons|loyalty|returns|settings|shipping|reports|audit|style-guide)\/?$/;

export function isCachedAppRoute(pathname: string): boolean {
  return cachedRoutes.test(pathname);
}
