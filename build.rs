fn main() {
    winresource::WindowsResource::new()
        .set_icon("DDClip.ico")
        .compile()
        .unwrap();
}
