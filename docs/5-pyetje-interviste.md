# Pyetje interviste

## Arkitektura

1. **Si e ke ndarë backend-in?** Një projekt me foldera: Controllers (HTTP), Services (logjika), Entities (tabelat), Data (databaza). Controller-at janë të shkurtër dhe gjithë logjika është në services.
2. **Pse s'ke repository pattern?** EF Core `DbContext` është vetë një repository. Një shtresë tjetër do shtonte kod pa përfitim në këtë projekt.
3. **Pse vetëm dy interfejsa?** Interfejs shtoj vetëm kur më duhen dy implementime. `IClock` dhe `ICurrentUser` kanë një version të rremë në teste.

## Siguria

4. **Ku e ruan JWT-në në frontend dhe pse?** Në memorie. `localStorage` e lexon çdo script, pra një bug XSS do e vidhte. Refresh token-i është në cookie `httpOnly`.
5. **Si bëhet logout me JWT?** JWT s'mund të anulohet, por anulohet refresh token-i dhe JWT skadon pas 15 minutash.
6. **Pse i njëjti mesazh për email të gabuar dhe fjalëkalim të gabuar?** Që sulmuesi të mos mësojë cilat email-e ekzistojnë.
7. **Pse 404 e jo 403 për tiketën e dikujt tjetër?** 403 do tregonte që tiketa ekziston.
8. **Pse kontrollon lejet në backend nëse frontend-i i fsheh butonat?** Kushdo mund ta thërrasë API-n direkt (p.sh. me Postman).

## Databaza

9. **Si e shmang që dy agjentë ta mbishkruajnë njëri-tjetrin?** Optimistic concurrency me kolonën `xmin` të PostgreSQL. I dyti merr 409.
10. **Pse s'i fshin përdoruesit?** I çaktivizon (`IsActive = false`), që komentet dhe historia e tyre të mbeten.
11. **Pse s'i ruan file-at në databazë?** Databaza është për të dhëna të strukturuara. File-at e mëdhenj e ngadalësojnë dhe e rëndojnë backup-in.

## Background jobs dhe email

12. **Çka është outbox pattern?** Email-in e ruaj në databazë bashkë me ndryshimin, dhe një job e dërgon më vonë. Request-i mbetet i shpejtë dhe dështimet provohen prapë.
13. **Si e teston kodin që varet nga koha?** Me `IClock`: në teste përdor `FakeClock` dhe e lëviz kohën si dua.
14. **Çka ndodh nëse një job hedh exception?** `PeriodicJob` e kap, e shkruan në log dhe provon prapë në raundin tjetër.

## Testet dhe DevOps

15. **Pse PostgreSQL i vërtetë në integration tests?** Databaza në memorie s'ka sequence, `xmin` apo constraint-e unike. Disa gabime shfaqen vetëm në databazën e vërtetë.
16. **Çka bën CI?** Në çdo push, GitHub Actions bën build dhe teston backend-in, dhe bën lint dhe build për frontend-in.
17. **Çka është multi-stage Docker build?** Kodi ndërtohet në një image të madh me kompajler, dhe vetëm rezultati kopjohet në një image të vogël.
18. **Pse frontend-i e përcjell `/api` te backend-i?** Browser-i sheh një adresë të vetme, kështu s'ka probleme me CORS dhe cookie-t funksionojnë.
