# a file as an older version writes it: this one's without its line, and one real file of an older version
D=e2e.CONFIG/"savestates"; raw=(D/"t546-a.fosave").read_bytes(); i=raw.index(b"campzones = "); j=raw.index(b"\n",i)+1; (D/"t546-old.fosave").write_bytes((raw[:i]+raw[j:]).replace(b"name = t546-a",b"name = t546-old",1))
take("Meds",first1("Meds",R("before"))); rest("t546-old"); R("a file without the line: all stand?"); rest("seamq",3); show("seamq (0.24.505)",feet())
