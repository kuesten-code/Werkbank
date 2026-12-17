-- Ergänzt die Demodaten für Screenshots (nur Demo-Stack!): englischer Kunde mit Reverse-Charge-Rechnung,
-- Zahlungen zu bezahlten Belegen (sonst bleibt Saldo leer) und Angebote. Mehrfach ausführbar.
UPDATE host."Customers" SET "Name"='Northwind Digital Ltd', "Address"='14 Harcourt Street', "PostalCode"='D02 YX88', "City"='Dublin',
  "Country"='Ireland', "Phone"='+353 1 555 0142', "Email"='accounts@northwind-digital.example', "Salutation"=null, "DocumentLanguage"=1
WHERE "CustomerNumber"='K-0004';
UPDATE faktura."Invoices" SET "IsReverseCharge"=true WHERE "InvoiceNumber"='RE-2026-0008';
UPDATE faktura."InvoiceItems" it SET "VatRate"=0, "Description"=v.d FROM (VALUES
 (1,'Phase 1 – Concept & architecture'),(2,'Requirements analysis and workshop'),(3,'System architecture and technology selection'),
 (4,'Functional and technical specification'),(5,'Phase 2 – Backend development'),(6,'REST API development (ASP.NET Core)'),
 (7,'Database design and migration (PostgreSQL)'),(8,'Unit and integration tests'),(9,'Phase 3 – Frontend & deployment'),
 (10,'Frontend development (Blazor)'),(11,'CI/CD pipeline and Docker deployment'),(12,'Training and handover documentation')) v(p,d)
WHERE it."InvoiceId"=(SELECT "Id" FROM faktura."Invoices" WHERE "InvoiceNumber"='RE-2026-0008') AND it."Position"=v.p;
INSERT INTO faktura."InvoicePayments" ("InvoiceId","Amount","PaymentDate","CreatedAt")
SELECT i."Id", round(sum(it."Quantity"*it."UnitPrice"*(1+it."VatRate"/100)),2), i."PaidDate", now()
FROM faktura."Invoices" i JOIN faktura."InvoiceItems" it ON it."InvoiceId"=i."Id"
WHERE i."Status"=2 AND NOT EXISTS (SELECT 1 FROM faktura."InvoicePayments" p WHERE p."InvoiceId"=i."Id") GROUP BY i."Id", i."PaidDate";
INSERT INTO recepta."DocumentPayments" ("Id","DocumentId","Amount","PaymentDate","CreatedAt")
SELECT gen_random_uuid(), d."Id", d."AmountGross", coalesce(d."PaidDate", d."InvoiceDate"), now() FROM recepta."Documents" d
WHERE d."Status"='Paid' AND NOT EXISTS (SELECT 1 FROM recepta."DocumentPayments" p WHERE p."DocumentId"=d."Id");
INSERT INTO offerte."Angebote" ("Id","Angebotsnummer","KundeId","Status","Erstelldatum","GueltigBis","Referenz","EmailAnzahl","DruckAnzahl","VersendetAm","AngenommenAm") VALUES
 ('11111111-0000-0000-0000-000000000001','AN-2026-0012',4,'Angenommen','2026-11-02','2026-12-02','Customer portal – phase 2',1,0,'2026-11-02','2026-11-10'),
 ('11111111-0000-0000-0000-000000000002','AN-2026-0013',2,'Versendet','2026-11-24','2026-12-24','Wartungsvertrag 2027',1,0,'2026-11-24',null),
 ('11111111-0000-0000-0000-000000000003','AN-2026-0014',1,'Entwurf','2026-12-10','2027-01-09','Website-Relaunch',0,0,null,null),
 ('11111111-0000-0000-0000-000000000004','AN-2026-0011',3,'Abgelehnt','2026-10-15','2026-11-14','Praxis-Website',1,0,'2026-10-15',null)
ON CONFLICT DO NOTHING;
INSERT INTO offerte."Angebotspositionen" ("Id","AngebotId","Position","Text","Menge","Einzelpreis","Steuersatz","IsHeader","Einheit")
SELECT gen_random_uuid(), v.a::uuid, v.p, v.t, v.m, v.e, v.s, false, v.u FROM (VALUES
 ('11111111-0000-0000-0000-000000000001',1,'Requirements workshop',8,135,0,'h'),
 ('11111111-0000-0000-0000-000000000001',2,'Frontend development (Blazor)',40,110,0,'h'),
 ('11111111-0000-0000-0000-000000000002',1,'Server-Wartung (monatlich)',12,180,19,'Monat'),
 ('11111111-0000-0000-0000-000000000003',1,'Konzept und Design',16,120,19,'h'),
 ('11111111-0000-0000-0000-000000000003',2,'Umsetzung CMS',40,110,19,'h'),
 ('11111111-0000-0000-0000-000000000004',1,'Website mit Terminbuchung',1,3900,19,null)) v(a,p,t,m,e,s,u)
WHERE NOT EXISTS (SELECT 1 FROM offerte."Angebotspositionen" x WHERE x."AngebotId"=v.a::uuid AND x."Position"=v.p);
