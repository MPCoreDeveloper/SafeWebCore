namespace RequestBlockingDemo;

/// <summary>
/// The demo's pages. Plain HTML without inline CSS or scripts, so they stay readable under the strict CSP that
/// <c>AddNetSecureHeadersStrictAPlus()</c> applies to every allowed response.
/// </summary>
internal static class DemoPages
{
    public const string Home =
        """
        <!DOCTYPE html>
        <html lang="nl">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>SafeWebCore.RequestBlocking demo</title>
        </head>
        <body>
        <h1>SafeWebCore.RequestBlocking demo</h1>
        <p>
          Deze demo laat zien hoe je aanvaller-verkeer blokkeert v&oacute;&oacute;r je endpoints, hoe een browser een
          pagina krijgt en een API alleen een statuscode, en hoe een fraudeverdict via de brug een echt IP-ban wordt.
        </p>
        <h2>Probeer het</h2>
        <ul>
          <li><a href="/api/products">/api/products</a> &mdash; normaal toegestaan (jouw land is NL).</li>
          <li><a href="/wp-admin">/wp-admin</a> &mdash; geblokkeerd door de padregel.</li>
          <li><a href="/health">/health</a> &mdash; nooit geblokkeerd (excluded path).</li>
          <li><a href="/demo/me">/demo/me</a> &mdash; jouw IP, land en ban-status.</li>
        </ul>
        <h2>Met curl</h2>
        <pre>
        # 1. Doe alsof je uit de Verenigde Staten komt: geblokkeerd, met HTML-pagina
        curl -i -H "X-Demo-Country: US" -H "Accept: text/html" http://localhost:60292/

        # 2. Zelfde client, maar als API-call: alleen de statuscode
        curl -i -H "X-Demo-Country: US" -H "Accept: application/json" http://localhost:60292/api/products

        # 3. Scanner-signaal: de fraudedetector herkent de scanner en de brug bant je IP
        curl -i -X POST -H "User-Agent: OWASP ZAP" -H "X-ZAP-Initiator: 1" http://localhost:60292/demo/fraud

        # 4. Nu geblokkeerd (AutoBan), ook voor je browser
        curl -i http://localhost:60292/demo/me

        # 5. Jezelf weer vrijgeven
        curl -i -X POST http://localhost:60292/demo/unban
        </pre>
        <p>
          De ban duurt in deze demo twee minuten. <code>/demo/unban</code> is uitgezonderd van de blokkade, zodat je
          jezelf altijd kunt bevrijden.
        </p>
        </body>
        </html>
        """;
}
