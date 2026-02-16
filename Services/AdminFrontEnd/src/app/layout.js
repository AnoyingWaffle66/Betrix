import './globals.css'
import { AuthWrap } from "./AuthWrap"
import Header from "./components/header"
import Footer from "./components/footer"

export const metadata = {
  title: "Betrix Official",
};

export default function Layout({ children }) {
  return (
    <html lang="en">
      <body className="bg-betrixBlack min-h-screen flex flex-col">
        <Header />
        <main className="flex-1">
          <AuthWrap>
            {children}
          </AuthWrap>
        </main>
        <Footer />
      </body>
    </html>
  );
}
