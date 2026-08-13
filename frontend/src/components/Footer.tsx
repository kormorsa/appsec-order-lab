const Footer = () => (
    <footer className="site-footer">
        <div className="container site-footer-inner">
            <p className="footer-brand">🥗 FreshBite</p>
            <p className="footer-tagline">A simple food-ordering web app, served fresh.</p>
            <p className="footer-copy">© {new Date().getFullYear()} kormorsa — demo project.</p>
        </div>
    </footer>
);

export default Footer;
