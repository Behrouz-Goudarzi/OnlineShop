import { useEffect } from 'react';
import { siteGraph } from '../../lib/schema';
import { useSite } from '../../state/SiteProvider';

/** Organization + WebSite graph, refreshed once the live site settings arrive. */
export function SiteGraph() {
  const { settings } = useSite();

  useEffect(() => {
    const id = 'site-graph-jsonld';
    document.getElementById(id)?.remove();
    const script = document.createElement('script');
    script.id = id;
    script.type = 'application/ld+json';
    script.textContent = JSON.stringify(siteGraph(settings));
    document.head.appendChild(script);
  }, [settings]);

  return null;
}
