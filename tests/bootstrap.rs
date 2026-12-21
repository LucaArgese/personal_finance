use std::process::Command;

#[test]
fn binary_exits_successfully_without_output() {
    let output = Command::new(env!("CARGO_BIN_EXE_personal_finance"))
        .output()
        .expect("run the freshly built binary");

    assert!(output.status.success(), "{output:?}");
    assert!(output.stdout.is_empty());
    assert!(output.stderr.is_empty());
}
