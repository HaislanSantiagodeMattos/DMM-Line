# Substituicao segura da Digital-7

Esta aplicacao deixou de depender da fonte `Digital-7` e passou a renderizar caracteres por segmentos no proprio WPF.

## Motivo

- O visual "display de 7 segmentos" e funcional.
- O arquivo da fonte e o nome `Digital-7` nao devem ser redistribuidos como se fossem parte do produto sem licenca apropriada.
- A nova implementacao evita copiar curvas, metricas tipograficas, nome comercial e dados internos da fonte original.

## Criterios adotados

- O nome da substituta e neutro: `SevenSegmentText`.
- O desenho foi refeito como segmentos geometricos genericos.
- O conjunto prioriza os caracteres usados na tela de aquisicao: digitos, `:`, `.`, `-`, unidades e siglas como `VDC`, `VAC`, `OHM`, `Hz`, `mA`, `mV`.
- Simbolos que nao existem naturalmente em 7 segmentos, como `u/µ` e `Ω`, sao aproximados para manter a legibilidade operacional sem reproduzir uma fonte existente.

## Referencias de IP consultadas

- U.S. Copyright Office, Circular 33: typeface, fonts e lettering nao sao protegidos como copyright da mesma forma que software de fonte.
- 37 CFR 202.1(e): `Typeface as typeface` aparece como material nao sujeito a copyright.
- USPTO: nomes de produto e marcas podem ser protegidos por trademark, entao o nome `Digital-7` nao deve ser reutilizado.

## Limite desta nota

Isto e uma diretriz tecnica de reducao de risco para o projeto, nao parecer juridico formal.
