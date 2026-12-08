<?xml version="1.0" encoding="UTF-8"?>
<SCL xmlns="http://www.iec.ch/61850/2003/SCL" version="2007" revision="B">
  <Header id="DemoStation" version="1" revision="0" toolID="SclTrim.Sample" nameStructure="IEDName">
    <History>
      <Hitem version="1" revision="0" when="2026-03-20T10:00:00" who="sample" what="create" why="unit-test" />
    </History>
  </Header>
  <Substation name="S1" desc="Demo Substation">
    <VoltageLevel name="V1" desc="110kV">
      <Bay name="Bay1">
        <LNode iedName="P1" ldInst="PROT" lnClass="PDIF" lnInst="1" />
        <LNode iedName="P2" ldInst="PROT" lnClass="PDIF" lnInst="1" />
      </Bay>
    </VoltageLevel>
  </Substation>
  <Communication>
    <SubNetwork name="ProcessBus" type="8-MMS">
      <ConnectedAP iedName="P1" apName="AP1">
        <Address>
          <P type="IP">192.168.1.10</P>
        </Address>
        <GSE ldInst="PROT" cbName="gcbTrip">
          <Address>
            <P type="MAC-Address">01-0C-CD-01-00-01</P>
            <P type="APPID">0001</P>
            <P type="VLAN-ID">000</P>
            <P type="VLAN-PRIORITY">4</P>
          </Address>
          <MinTime unit="ms" multiplier="">2</MinTime>
          <MaxTime unit="ms" multiplier="">5000</MaxTime>
        </GSE>
      </ConnectedAP>
      <ConnectedAP iedName="P2" apName="AP1">
        <Address>
          <P type="IP">192.168.1.11</P>
        </Address>
        <GSE ldInst="PROT" cbName="gcbBlk">
          <Address>
            <P type="MAC-Address">01-0C-CD-01-00-02</P>
            <P type="APPID">0002</P>
            <P type="VLAN-ID">000</P>
            <P type="VLAN-PRIORITY">4</P>
          </Address>
          <MinTime unit="ms" multiplier="">2</MinTime>
          <MaxTime unit="ms" multiplier="">5000</MaxTime>
        </GSE>
      </ConnectedAP>
      <ConnectedAP iedName="C1" apName="S1">
        <Address>
          <P type="IP">192.168.1.20</P>
        </Address>
      </ConnectedAP>
    </SubNetwork>
  </Communication>
  <IED name="P1" desc="Protection 1" type="REL" manufacturer="Demo" configVersion="1.0">
    <AccessPoint name="AP1">
      <Server>
        <LDevice inst="PROT" desc="Protection LD">
          <LN0 lnClass="LLN0" inst="" lnType="LLN0_P">
            <DataSet name="dsTrip" desc="Trip">
              <FCDA ldInst="PROT" lnClass="PDIF" lnInst="1" doName="Op" fc="ST" />
            </DataSet>
            <GSEControl name="gcbTrip" datSet="dsTrip" confRev="1" appID="P1_TRIP" type="GOOSE" />
            <Inputs>
              <ExtRef iedName="P2" ldInst="PROT" prefix="" lnClass="PDIF" lnInst="1" doName="Op" daName="general"
                      srcLDInst="PROT" srcLNClass="LLN0" srcCBName="gcbBlk" serviceType="GOOSE" />
            </Inputs>
          </LN0>
          <LN lnClass="PDIF" inst="1" lnType="PDIF_P" />
        </LDevice>
      </Server>
    </AccessPoint>
  </IED>
  <IED name="P2" desc="Protection 2" type="REL" manufacturer="Demo" configVersion="1.0">
    <AccessPoint name="AP1">
      <Server>
        <LDevice inst="PROT">
          <LN0 lnClass="LLN0" inst="" lnType="LLN0_P">
            <DataSet name="dsBlk">
              <FCDA ldInst="PROT" lnClass="PDIF" lnInst="1" doName="Op" fc="ST" />
            </DataSet>
            <GSEControl name="gcbBlk" datSet="dsBlk" confRev="1" appID="P2_BLK" type="GOOSE" />
          </LN0>
          <LN lnClass="PDIF" inst="1" lnType="PDIF_P" />
        </LDevice>
      </Server>
    </AccessPoint>
  </IED>
  <IED name="C1" desc="Control" type="CTRL" manufacturer="Demo" configVersion="1.0">
    <AccessPoint name="S1">
      <Server>
        <LDevice inst="CTRL">
          <LN0 lnClass="LLN0" inst="" lnType="LLN0_C" />
          <LN lnClass="CSWI" inst="1" lnType="CSWI_C" />
        </LDevice>
      </Server>
    </AccessPoint>
  </IED>
  <DataTypeTemplates>
    <LNodeType id="LLN0_P" lnClass="LLN0">
      <DO name="Mod" type="ENC_Mod" />
      <DO name="Beh" type="ENS_Beh" />
    </LNodeType>
    <LNodeType id="LLN0_C" lnClass="LLN0">
      <DO name="Mod" type="ENC_Mod" />
    </LNodeType>
    <LNodeType id="PDIF_P" lnClass="PDIF">
      <DO name="Op" type="ACT_Op" />
    </LNodeType>
    <LNodeType id="CSWI_C" lnClass="CSWI">
      <DO name="Pos" type="DPC_Pos" />
    </LNodeType>
    <DOType id="ENC_Mod" cdc="ENC">
      <DA name="stVal" bType="Enum" type="Mod" fc="ST" />
    </DOType>
    <DOType id="ENS_Beh" cdc="ENS">
      <DA name="stVal" bType="Enum" type="Beh" fc="ST" />
    </DOType>
    <DOType id="ACT_Op" cdc="ACT">
      <DA name="general" bType="BOOLEAN" fc="ST" />
    </DOType>
    <DOType id="DPC_Pos" cdc="DPC">
      <DA name="stVal" bType="Dbpos" fc="ST" />
    </DOType>
    <EnumType id="Mod">
      <EnumVal ord="1">on</EnumVal>
      <EnumVal ord="2">blocked</EnumVal>
    </EnumType>
    <EnumType id="Beh">
      <EnumVal ord="1">on</EnumVal>
      <EnumVal ord="2">blocked</EnumVal>
    </EnumType>
  </DataTypeTemplates>
</SCL>
