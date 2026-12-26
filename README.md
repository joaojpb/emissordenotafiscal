# Emissor NFS-e para Windows

Aplicativo de desktop para informar o CNPJ do cliente e o valor do serviço. A integração inicial envia uma DPS assinada à SEFIN Nacional e salva o XML retornado e uma representação auxiliar em PDF.

## Estado

Protótipo funcional de interface, geração de XML, assinatura e transporte. Compilação e geração local de DPS e assinatura foram verificadas com certificado de teste. A emissão na API ainda precisa ser homologada com o certificado e o cadastro reais do prestador. O PDF é uma representação simplificada, sem garantia de conformidade visual com o DANFSe oficial. O XML autorizado é o documento fiscal oficial.

O escopo inicial é NFS-e de serviços nacionais, com CNPJ numérico e certificado A1 instalado no Windows. Não cobre NF-e de mercadorias, cancelamento, substituição, certificados A3 ou todos os cenários tributários e campos da reforma tributária. A integração pode exigir ajustes conforme o município, o regime e o serviço.

## Compilar

No Windows, com .NET Framework 4.8 instalado, execute:

```powershell
powershell -ExecutionPolicy Bypass -File .\Compilar.ps1
```

O executável será criado em `bin\EmissorNfse.exe`. O compilador utilizado é o C# do .NET Framework presente no Windows.

## Configuração inicial

1. Confirme com a contabilidade o enquadramento do PJ, o município, o código nacional do serviço, descrição, regime, retenções, tributos estimados e se existem campos adicionais obrigatórios. O código de serviço e os percentuais não devem ser adivinhados.
2. Instale o certificado A1 do prestador em Certificados do Usuário Atual > Pessoal, com chave privada. Não envie o arquivo PFX nem a senha ao GitHub.
3. Confirme o credenciamento para a API no Painel do Contribuinte do Emissor Nacional.
4. Em Configurações, preencha os dados confirmados. Use ambiente 2 para testes. Reserve uma série DPS exclusiva e ainda não utilizada por outros sistemas. O contador local começa em 1 e não deve ser apagado ou reutilizado.
5. Selecione o certificado, salve e teste em produção restrita. Só altere para ambiente 1 após validar com a contabilidade e testar o fluxo.
6. Informe o CNPJ e o valor sem separador de milhar, por exemplo `1234,56`, e confirme a emissão.

### Campos tributários

Para ME/EPP, informe a alíquota nominal do Simples confirmada pela contabilidade no campo de alíquota SN. Para MEI, o aplicativo utiliza o indicador previsto para esse regime. Para não optantes, preencha os três percentuais estimados. Os campos não utilizados pelo regime podem ficar vazios. Outros tributos e situações especiais ainda exigem implementação e validação.

## Compilação no GitHub

O fluxo **Compilar Windows** gera o executável como artefato na aba Actions. A execução depende de GitHub Actions habilitado no repositório.

## Arquivos e recuperação

Os arquivos ficam em `%LOCALAPPDATA%\EmissorNfse`. Cada tentativa guarda a DPS assinada e, quando recebidos, a resposta, o XML autorizado e o PDF. A pasta contém dados fiscais e deve ser protegida e incluída no backup. A chave privada e a senha não são gravadas pelo aplicativo.

Se houver falha após o início do envio, o aplicativo bloqueia novas emissões até a reconciliação manual. Consulte a DPS no Emissor Nacional antes de usar **Resolver pendência**. Se houver nota autorizada, obtenha e arquive o XML antes de liberar o bloqueio. Não repita uma emissão sem verificar a situação.

## Referências

- [Documentação técnica oficial](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/documentacao-atual)
- [APIs de produção e produção restrita](https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/apis-prod-restrita-e-producao)
- [Perguntas frequentes](https://www.gov.br/nfse/pt-br/perguntas-frequentes)

O aplicativo utiliza o leiaute 1.01. A documentação oficial também apresenta o leiaute 1.02. Verifique a compatibilidade e as regras vigentes antes de habilitar produção.
